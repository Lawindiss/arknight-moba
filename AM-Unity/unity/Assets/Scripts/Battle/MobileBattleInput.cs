using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        // Project from the rendered hero's feet. Both release and preview use
        // this pixel so relief, target picking and direction correction remain
        // the same as a normal tap on that location.
        internal bool MobileAimPointer(Rect area,string self,AimShape shape,Vector2 delta,out Vector2 cursor,string spell=null)
        {
            cursor=Vector2.zero;
            if(string.IsNullOrEmpty(self) || !actors.TryGetValue(self,out var actor) || !actor.unit.alive)return false;
            var origin=actor.root.transform.position;
            float reach=spell==null?shape?.range??0:SummonerArea(spell).reach;
            var offset=MobileTouchState.GroundOffset(delta,reach,Mathf.Abs((viewAngle*Vector3.forward).y));
            cursor=spell==null?ScreenPoint(area,origin.x+offset.x,0,origin.z+offset.y):
                GroundScreen(area,actor.unit.x+offset.x,actor.unit.z+offset.y);
            return true;
        }
    }

    public sealed partial class LanClient
    {
        readonly MobileTouchState mobileTouches=new MobileTouchState();
        bool returnArmedAtPress, touchWindup;
        BattleTouch[] touchSamples=new BattleTouch[8];
        MobileInputGate mobileGate;

        static Rect MobileSafe(Rect area)=>Application.isMobilePlatform
            ?MobileBattleLayout.SafeArea(area,Screen.safeArea,Screen.height,InterfaceScale):area;

        Rect BattlePanelBounds(float width,float height)
        {
            var area=new Rect(0,0,width,height);
            if(Application.isMobilePlatform && (rulesTraining!=null || localView!=null && playingReplay==null))
                return MobileBattleLayout.Panel(area,MobileSafe(area));
            return new Rect(14,12,width-28,height-24);
        }

        void OnApplicationPause(bool paused)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(paused)exitPrompt60=default;
#endif
            if(Application.isMobilePlatform)MobileActivation(true,paused);
        }

        void MobileActivation(bool pauseEvent,bool blocked)
        {
            if(!mobileGate.Update(pauseEvent,blocked))return;
            battlefield?.CancelMapPing();
            mobileTouches.Reset(true);
            panelFinger=-1;
            ResetTouchAttack();
            EndCameraGesture();
            ResetTouchLesson();
            CancelPointerDrag();
            cancelMovement=true;
            aiming=null;
            if(rulesTraining!=null)
            {
                InterruptTrainingControls();
                return;
            }
            media?.Suspend(mobileGate.Blocked,pausedReplay && playingReplay!=null?null:localView,
                playingReplay!=null?followId:LocalId);
            if(localView==null || rulesTraining!=null || playingReplay!=null)return;
#if UNITY_ANDROID && !UNITY_EDITOR
            mobileFrames.Activation(mobileGate.Blocked);
#endif
            if(mobileGate.Blocked)
            {
                // The OS may suspend the app before Update runs again. Clear
                // a held direction or pending one-tick release immediately.
                if(string.IsNullOrEmpty(localView.winner) && movement.Read(Vector2.zero,Time.unscaledTime,false,true))
                    Order(new BattleOrder{type="move"});
            }
        }

        MobileBattleLayout TouchLayout(Rect area)
        {
            var safe=MobileSafe(area);
            return new MobileBattleLayout(safe,MobileBattleLayout.BattleAnchor(safe),BattleMini(area),InputCaster()?.hero=="talulah");
        }

        bool ReadBattleTouches()
        {
            float scale=InterfaceScale;
            var area=new Rect(0,0,Screen.width/scale,Screen.height/scale);
            var layout=TouchLayout(area);
            int count=CollectTouches(Vector2.zero);
            if(TouchPanelTap(layout,touchSamples,count))return true;
            if(!score && !dockMenu)ApplyMobileTouches(area,layout,touchSamples,count);
            return false;
        }

        int CollectTouches(Vector2 origin)
        {
            float scale=InterfaceScale;
            int count=Input.touchCount;
            if(count>touchSamples.Length)Array.Resize(ref touchSamples,count);
            for(int i=0;i<count;i++)
            {
                var t=Input.GetTouch(i);
                touchSamples[i]=new BattleTouch(t.fingerId,t.phase,MobileBattleLayout.ToGui(t.position,Screen.height,scale)-origin);
            }
            return count;
        }

        void ApplyMobileTouches(Rect area,MobileBattleLayout layout,BattleTouch[] samples,int count)
        {
            if(store || score || tactics || dockMenu || cancelMovement || mobileGate.Blocked)
            {
                battlefield?.CancelMapPing();
                EndTouchPan();
                mobileTouches.Reset(count>0);
                ResetTouchAttack();
                return;
            }
            if(mobileTouches.CapturingSkill &&
                (aiming!=(mobileTouches.Summoning?"summon":"skill") || slot!=mobileTouches.Slot || DropCoolingAim()))
                mobileTouches.DropSkill();
            bool held=mobileTouches.CapturingSkill;
            var me=InputCaster();
            if(attackLock!=null && battlefield.LockedEnemy(me,attackLock)==null)ClearAttackLock();
            bool winding=me?.attack188?.phase=="windup";
            if(touchWindup && !winding && me?.alive==true)movement.RefreshHeldDirection();
            touchWindup=winding;
            int skillCount=FourthSkill.Count(me?.hero);
            var action=mobileTouches.Read(layout,samples,count,aiming!=null,skillCount,true,me?.points>0,allowPan:me?.alive==true,allowPings:true);
            ApplyTouchPan(area);
            if(HandleTouchPing(action,area,layout,false))return;
            if(action==MobileAction.Minimap || action==MobileAction.Zoom || action==MobileAction.Follow)
            {
                ResetTouchAttack();
                TouchMapAction(action,layout);
                return;
            }
            if(me?.alive==false)
            {
                aiming=null;
                mobileTouches.Reset();
                ResetTouchAttack();
                return;
            }
            bool released=held && !mobileTouches.CapturingSkill;
            DispatchMobileAction(area,me,action,held);
            // Unity can report Ended and the next Began in either order in
            // one frame. Finish the old slot before reading the new origin.
            if(!released)return;
            var next=mobileTouches.ReadSkillPress(layout,samples,count,skillCount,true,me?.points>0,Time.unscaledTime);
            if(next!=MobileAction.None)DispatchMobileAction(area,me,next,false);
        }

        void DispatchMobileAction(Rect area,Unit me,MobileAction action,bool held)
        {
            if(lookingAtMap && (mobileTouches.NewStick || action==MobileAction.Attack || action==MobileAction.Aim || action==MobileAction.Summon))
                EndCameraGesture();
            // Never route an unarmed touch through LocalPoint's desktop move
            // fallback. A miss must not clear a lock or interrupt steering.
            if(action==MobileAction.Field && aiming==null)
            {
                var pointed=battlefield.PickTarget(area,mobileTouches.Point,options.team,false,false);
                if(pointed!=null)TouchFire(me,pointed.id);
                return;
            }
            if(action!=MobileAction.Attack && action!=MobileAction.None)
                ResetTouchAttack(action==MobileAction.Recall);
            // Self casts also wait for release so the cancel zone works for all spells.
            if(held && !mobileTouches.CapturingSkill && aiming=="summon" &&
                (action==MobileAction.None || action==MobileAction.Cast) && SelfSummoner(AimedSummoner))
            {
                BattleHotkey("summon",slot);
                return;
            }
            // An expired anchor must not turn a return gesture into a new throw.
            if(held && !mobileTouches.CapturingSkill && aiming=="skill" && returnArmedAtPress)
            {
                returnArmedAtPress=false;
                aiming=null;
                if(action==MobileAction.None || action==MobileAction.Cast)TryUlpianReturn(slot);
                return;
            }
            if(held && !mobileTouches.CapturingSkill && aiming=="skill" &&
                (action==MobileAction.None || action==MobileAction.Cast))
            {
                var shape=CurrentAim(slot)?.shape;
                if(shape=="self" || shape=="selfCircle" || shape=="buff")
                {
                    BattleHotkey("skill",slot);
                    return;
                }
            }
            if(held && action==MobileAction.None && mobileTouches.QuickTap && SuggestedTarget() is Unit suggested)
            {
                CastSuggestion(suggested);
                return;
            }
            switch(action)
            {
                case MobileAction.Summon:
                    returnArmedAtPress=false;
                    if(options.summons==null || mobileTouches.Slot>=options.summons.Length ||
                        !Aim("summon",mobileTouches.Slot))
                    {
                        mobileTouches.DropSkill();
                        aiming=null;
                    }
                    else ResetCursorAttack();
                    break;
                case MobileAction.Recall:
                    Order(new BattleOrder{type="recall"});
                    break;
                case MobileAction.Restore:
                    aiming=null;
                    Order(new BattleOrder{type="heal"});
                    break;
                case MobileAction.Learn:
                    SkillKeyDown(mobileTouches.Slot,true);
                    break;
                case MobileAction.Aim:
                    returnArmedAtPress=ReturnCaster(mobileTouches.Slot)!=null;
                    if(!Aim("skill",mobileTouches.Slot))
                    {
                        mobileTouches.DropSkill();
                        returnArmedAtPress=false;
                    }
                    else ResetCursorAttack();
                    break;
                case MobileAction.Cancel:
                    aiming=null;
                    break;
                case MobileAction.Cast:
                    if(TouchAimPointer(area,out var cursor) &&
                        battlefield.IssuePoint(area,cursor,options.team,true,LocalPoint,false,
                            GroundOnly(aiming,slot),LocalId,aiming=="skill"?slot:-1))break;
                    aiming=null;
                    break;
                case MobileAction.Attack:
                    aiming=null;
                    ReadTouchAttack(me);
                    break;
                case MobileAction.None:
                    if(!mobileTouches.Attacking)touchFocus=null;
                    break;
                case MobileAction.Field:
                    battlefield.IssuePoint(area,mobileTouches.Point,options.team,true,LocalPoint,false,
                        GroundOnly(aiming,slot),LocalId,aiming=="skill"?slot:-1);
                    break;
            }
        }

        bool TouchAimPointer(Rect area,out Vector2 cursor)
        {
            cursor=default;
            if(slot!=mobileTouches.Slot || aiming!=(mobileTouches.Summoning?"summon":"skill"))return false;
            return battlefield.MobileAimPointer(area,LocalId,aiming=="skill"?CurrentAim(slot):null,
                mobileTouches.AimDelta,out cursor,AimedSummoner);
        }

        bool CancellingTouch(Rect area)=>mobileTouches.Dragging && !mobileTouches.CanCast(TouchLayout(area));

        Vector2? MobilePreview(Rect area)
        {
            if(Event.current.type==EventType.Repaint && mobileTouches.Dragging && !CancellingTouch(area) &&
                TouchAimPointer(area,out var cursor))return cursor;
            return null;
        }

        void DrawAimHandle(Rect button)
        {
            var tint=Battlefield.AimBlue;
            Glass(button,tint,100,2);
            if(!mobileTouches.Dragging)return;
            float radius=mobileTouches.DragRadius;
            var handle=button.center+Vector2.ClampMagnitude(mobileTouches.Delta,radius);
            var ring=MobileBattleLayout.Centered(button.center,2*radius);
            Glass(ring,new Color(tint.r,tint.g,tint.b,.08f),60);
            Glass(ring,tint,60,1);
            Battlefield.Outline(button.center,handle,tint,1.5f);
            TouchDisc(MobileBattleLayout.Centered(handle,23),tint,true);
            Glass(MobileBattleLayout.Centered(handle,14),Color.white,9);
        }

        void DrawMobileControls(Rect area,ContentEntry hero)
        {
            if(dockMenu || Event.current.type!=EventType.Repaint)return;
            PrepareDock();
            var layout=TouchLayout(area);
            var me=InputCaster();
            if(me?.alive==false)return;
            DrawTouchPad(layout,mobileTouches,true);
            DrawTouchSpells(layout,me);
            int skillCount=FourthSkill.Count(me?.hero);
            for(int i=0;i<skillCount;i++)
            {
                var button=layout.Skill(i);
                DrawTouchSkill(button,hero,i);
                if(aiming=="skill" && slot==i)DrawAimHandle(button);
                int level=i==FourthSkill.Slot?FourthSkill.Rank(me):me?.skillLv!=null && i<me.skillLv.Length?me.skillLv[i]:0;
                for(int j=0;j<level;j++)
                    Glass(MobileBattleLayout.Centered(new Vector2(button.center.x+(j-(level-1)*.5f)*6,button.yMax-5),4),BattleGold,3);
                if(i!=FourthSkill.Slot && me?.points>0)
                {
                    var learn=layout.Learn(i);
                    Glass(learn,DockInk,18);
                    Glass(learn,DockMint,18,2);
                    var c=learn.center;
                    Glass(new Rect(c.x-6,c.y-1,12,2),DockMint,1);
                    Glass(new Rect(c.x-1,c.y-6,2,12),DockMint,1);
                }
            }
            if(aiming!=null || mobileTouches.Attacking && mobileTouches.AttackAiming)
                DrawTouchCancel(layout,mobileTouches);
        }

        static void TouchDisc(Rect r,Color edge,bool pressed=false)
        {
            Glass(r,new Color32(5,20,33,185),100);
            Glass(r,edge,100,pressed?3:1.6f);
            var inner=MobileBattleLayout.Centered(r.center,r.width-9);
            Glass(inner,new Color(edge.r,edge.g,edge.b,pressed?.4f:.1f),100);
            Glass(inner,new Color(edge.r,edge.g,edge.b,.55f),100,1);
        }

        void DrawTouchPad(MobileBattleLayout layout, MobileTouchState state,bool extended=false)
        {
            var pad=layout.Pad;
            if(state.Steering)pad.center=state.StickCenter;
            var center=pad.center;
            var edge=new Color32(182,231,247,192);
            Glass(pad,new Color32(5,20,36,116),100);
            Glass(pad,edge,100,1.5f);
            Glass(MobileBattleLayout.Centered(center,pad.width*.69f),new Color32(158,216,236,100),100,1);
            var axis=new Vector2(state.Move.x,-state.Move.y);
            for(int i=0;i<4;i++)
            {
                var dir=i==0?Vector2.right:i==1?Vector2.left:i==2?Vector2.up:Vector2.down;
                var tip=center+dir*pad.width*.45f;
                var side=new Vector2(-dir.y,dir.x)*6;
                Color tint=Vector2.Dot(dir,axis)>.5f?DockMint:edge;
                Battlefield.Outline(tip-dir*5+side,tip,tint,2);
                Battlefield.Outline(tip-dir*5-side,tip,tint,2);
            }
            var thumb=center+axis*pad.width*.31f;
            TouchDisc(MobileBattleLayout.Centered(thumb,pad.width*.39f),state.Steering?DockMint:edge,state.Steering);
            Glass(MobileBattleLayout.Centered(thumb,pad.width*.24f),new Color32(200,244,255,135),100);

            var attack=layout.Attack;
            TouchDisc(attack,BattleGold,state.Attacking && state.AttackKind==0);
            var hub=attack.center;
            float s=attack.width/88;
            var blade=new Vector2(1,-1)*s;
            var guard=new Vector2(1,1)*s;
            var cross=hub+new Vector2(-8,-3)*s;
            Battlefield.Outline(cross-blade*7,cross+blade*19,BattleGold,5*s);
            Battlefield.Outline(cross+blade*4,cross+blade*21,Color.white,2*s);
            Battlefield.Outline(cross-guard*7,cross+guard*7,BattleGold,3*s);
            BattleLabel(new Rect(hub.x-30,hub.y+5*s,60,22),"普攻",battleCenter,Color.white);
            if(!extended)return;
            if(state.Attacking && state.AttackAiming)
            {
                var color=state.AttackCancel?BattleRed:Battlefield.AimBlue;
                float radius=MobileTouchState.AttackRadius;
                var tip=hub+Vector2.ClampMagnitude(state.AttackDrag,radius);
                var ring=MobileBattleLayout.Centered(hub,2*radius);
                Glass(ring,new Color32(163,219,255,14),100);
                Glass(ring,color,100,1);
                if(ShowAttackGuide)Battlefield.Outline(hub,tip,color,1.5f);
                TouchDisc(MobileBattleLayout.Centered(tip,23),color,true);
                Glass(MobileBattleLayout.Centered(tip,14),Color.white,9);
            }
            TouchDisc(layout.LastHit,edge,state.Attacking && state.AttackKind==1);
            TouchDisc(layout.Tower,edge,state.Attacking && state.AttackKind==2);
            BattleLabel(layout.LastHit,"补兵",dockBadge,Color.white);
            BattleLabel(layout.Tower,"推塔",dockBadge,Color.white);
        }

        void DrawTouchCancel(MobileBattleLayout layout, MobileTouchState state)
        {
            bool cancel=state.Dragging && !state.CanCast(layout) || state.Attacking && state.AttackCancel;
            TouchDisc(layout.Cancel,BattleRed,cancel);
            BattleLabel(layout.Cancel,cancel?"松开\n取消":"取消",battleCenter,Color.white);
        }
    }
}
