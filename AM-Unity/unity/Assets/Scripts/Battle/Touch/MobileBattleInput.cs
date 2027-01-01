using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal Vector2 MobileGroundOffset(Vector2 delta,float range)=>
            MobileTouchState.GroundOffset(delta,range,Mathf.Abs((viewAngle*Vector3.forward).y));

        // Project from the rendered hero's feet. Both release and preview use
        // this pixel so relief, target picking and direction correction remain
        // the same as a normal tap on that location.
        internal bool MobileAimPointer(Rect area,string self,AimShape shape,Vector2 delta,out Vector2 cursor,string spell=null)
        {
            cursor=Vector2.zero;
            if(string.IsNullOrEmpty(self) || !actors.TryGetValue(self,out var actor) || !actor.unit.alive)return false;
            var origin=actor.root.transform.position;
            float reach=spell==null?shape?.range??0:SummonerArea(spell).reach;
            if(spell==null && actor.unit.hero=="wisdel" && shape?.shape=="area")reach=actor.unit.range;
            var offset=MobileGroundOffset(delta,reach);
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
            if(Application.isMobilePlatform && (rulesTraining!=null || localView!=null || rawMap!=null || library))
                return MobileBattleLayout.Panel(area,MobileSafe(area));
            return new Rect(14,12,width-28,height-24);
        }

        void OnApplicationPause(bool paused)
        {
            if(Application.isMobilePlatform)MobileActivation(true,paused);
        }

        void MobileActivation(bool pauseEvent,bool blocked)
        {
            if(!mobileGate.Update(pauseEvent,blocked))return;
            exitPress=default;
            battlefield?.CancelMapPing();
            waitingCast=null;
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
            mobileBudget.ResetWindow();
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
            return new MobileBattleLayout(safe,MobileBattleLayout.BattleAnchor(safe),BattleMini(area),localView?.cost!=null,SavedTouchButtons);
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
            if(store || score || tactics || attributesOpen || dockMenu || cancelMovement || mobileGate.Blocked)
            {
                battlefield?.CancelMapPing();
                EndTouchPan();
                mobileTouches.Reset(count>0);
                ResetTouchAttack();
                return;
            }
            if(mobileTouches.CapturingSkill && !mobileTouches.InspectOnly &&
                (aiming!=(mobileTouches.Summoning?"summon":"skill") || slot!=mobileTouches.Slot || DropCoolingAim()))
                mobileTouches.DropSkill();
            bool held=mobileTouches.CapturingSkill;
            var me=InputCaster();
            if(me?.gear30?.vision!=null && localView?.balanceP0==true)
                count=ReadVisionTouches(layout,samples,count,me);
            if(attackLock!=null && battlefield.LockedEnemy(me,attackLock)==null)ClearAttackLock();
            bool winding=me?.attack188?.phase=="windup";
            if(touchWindup && !winding && me?.alive==true)movement.RefreshHeldDirection();
            touchWindup=winding;
            var action=mobileTouches.Read(layout,samples,count,aiming!=null,HasCommand(me?.hero)?4:3,true,me?.points>0,
                allowPan:me?.alive==true,allowPings:true,wardPreviewP0:AimingWardP0,
                portraits:me?.alive==true?battlefield.Portraits:null);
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
            var next=mobileTouches.ReadSkillPress(layout,samples,count,HasCommand(me?.hero)?4:3,true,me?.points>0,Time.unscaledTime);
            if(next!=MobileAction.None)DispatchMobileAction(area,me,next,false);
        }

        bool touchChargeRelease;
        void DispatchMobileAction(Rect area,Unit me,MobileAction action,bool held)
        {
            if(action==MobileAction.None)RetryTouchAttack(me);
            else if(action!=MobileAction.Attack || mobileTouches.AttackStarted)queuedTouchTarget=null;
            if(held && !mobileTouches.CapturingSkill && (action==MobileAction.Cast || action==MobileAction.None) &&
                me?.hero=="viviana" && aiming=="skill" && slot==2 && Time.unscaledTime-aimedAt>=.45f)
                touchChargeRelease=true;
            if(lookingAtMap && (mobileTouches.NewStick || action==MobileAction.Attack || action==MobileAction.Aim || action==MobileAction.Summon))
                EndCameraGesture();
            // Never route an unarmed touch through LocalPoint's desktop move
            // fallback. A miss must not clear a lock or interrupt steering.
            if(action==MobileAction.Field && aiming==null)
            {
                if(TryWardPressP0(area,mobileTouches.Point,false))return;
                var ally=battlefield.PickHealTarget(area,mobileTouches.Point,me,false);
                if(ally!=null){ResetTouchAttack(true);AttackTarget(ally);return;}
                var pointed=battlefield.PickTarget(area,mobileTouches.Point,options.team,false,false);
                if(pointed!=null)TouchFire(me,pointed.id);
                return;
            }
            if(action!=MobileAction.Attack && action!=MobileAction.None)
                ResetTouchAttack(action==MobileAction.Recall);
            if(held && TouchFist(area,me,action))return;
            if(held && mobileTouches.SpearAim && aiming=="skill" && slot==2 &&
                me?.PatriotState?.destroy==true && TouchNorthThrow(area,me,action))return;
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
                if(action==MobileAction.None && PetSkill(me,slot))
                {
                    TapPetSkill(me,slot);
                    return;
                }
                var shape=CurrentAim(slot)?.shape;
                if(shape=="self" || shape=="selfCircle" || shape=="buff")
                {
                    BattleHotkey("skill",slot);
                    return;
                }
            }
            if(held && action==MobileAction.None && (mobileTouches.QuickTap || touchChargeRelease && !mobileTouches.CapturingSkill) && touchSuggestion!=null)
            {
                ConfirmShown(touchSuggestion);
                return;
            }
            switch(action)
            {
                case MobileAction.Summon:
                    returnArmedAtPress=false;
                    if(options.summons==null || mobileTouches.Slot>=options.summons.Length ||
                        !Aim("summon",mobileTouches.Slot))
                    {
                        mobileTouches.InspectSkill();
                        aiming=null;
                    }
                    else {ResetCursorAttack();touchSuggestion=SuggestedTarget();}
                    break;
                case MobileAction.Recall:
                    Order(new BattleOrder{type="recall"});
                    break;
                case MobileAction.Restore:
                    aiming=null;
                    Order(new BattleOrder{type="heal"});
                    break;
                case MobileAction.Learn:
                    int level=me==null?0:NextRankLevel(me,mobileTouches.Slot);
                    if(me?.level>0 && (level==0 || me.level<level))
                        ShowOrderResult(false,"learn",mobileTouches.Slot);
                    else SkillKeyDown(mobileTouches.Slot,true);
                    break;
                case MobileAction.Aim:
                    returnArmedAtPress=ReturnCaster(mobileTouches.Slot)!=null;
                    if(!Aim("skill",mobileTouches.Slot))
                    {
                        if(choosingNearlTarget && score)return;
                        mobileTouches.InspectSkill();
                        aiming=null;
                        returnArmedAtPress=false;
                    }
                    else
                    {
                        ResetCursorAttack();
                        if(slot==2 && me?.hero=="saria")
                        {
                            BeginFist(me,KeyCode.None,true);
                            break;
                        }
                        mobileTouches.SpearAim=slot==2 && me?.PatriotState?.destroy==true;
                        bool rethrow=mobileTouches.SpearAim && me.PatriotState.channel=="throw";
                        touchSuggestion=rethrow || returnArmedAtPress || PetSkill(me,slot)?null:SuggestedTarget();
                    }
                    break;
                case MobileAction.Cancel:
                    aiming=null;
                    break;
                case MobileAction.Cast:
                    if(TouchAimPointer(area,out var cursor) &&
                        battlefield.IssuePoint(area,cursor,options.team,true,LocalPoint,false,
                            GroundOnly(aiming,slot),LocalId,aiming=="skill"?slot:-1,aiming=="skill"?CurrentAim(slot):null))break;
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
                        GroundOnly(aiming,slot),LocalId,aiming=="skill"?slot:-1,aiming=="skill"?CurrentAim(slot):null);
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

        void DrawMobileControls(Rect area,ContentEntry hero)
        {
            if(dockMenu || Event.current.type!=EventType.Repaint)return;
            PrepareDock();
            var layout=TouchLayout(area);
            var me=InputCaster();
            string unusedHint=null;
            DrawVisionBar(TouchVisionBar(layout),me,true,ref unusedHint);
            if(me?.alive==false)return;
            DrawTouchPad(layout,mobileTouches,true);
            DrawTouchPortraits(me);
            if(!mobileTouches.AttackAiming)
            {
                bool queued=queuedTouchTarget!=null;
                var button=queued && queuedTouchKind==1?layout.LastHit:queued && queuedTouchKind==2?layout.Tower:layout.Attack;
                battlefield.DrawTouchAttackClock(button,me,queued);
            }
            DrawTouchSpells(layout,me);
            int count=HasCommand(me?.hero)?4:3;
            for(int i=0;i<count;i++)
            {
                var button=layout.Skill(i);
                DrawTouchSkill(button,hero,i);
                int level=OperatorRank(me,i);
                for(int j=0;j<level;j++)
                    Glass(MobileBattleLayout.Centered(new Vector2(button.center.x+(j-(level-1)*.5f)*6,button.yMax-5),4),BattleGold,3);
                if(i<3 && me?.points>0)
                {
                    var learn=layout.Learn(i);
                    int required=NextRankLevel(me,i);
                    Glass(learn,DockInk,18);
                    if(required==0 || me.level<required)
                    {
                        Glass(learn,DockEdge,18,1);
                        BattleLabel(learn,RankHint(required),dockHint,BattleDim);
                        continue;
                    }
                    Glass(learn,Gilt,18,2);
                    var c=learn.center;
                    Glass(new Rect(c.x-6,c.y-1,12,2),Gilt,1);
                    Glass(new Rect(c.x-1,c.y-6,2,12),Gilt,1);
                }
            }
            // Draw after neighbours and the upgrade icons so the rim is never cut off.
            if(aiming=="skill" && slot>=0 && slot<count)
                DrawAimHandle(layout.Skill(slot),layout,mobileTouches);
            else if(aiming=="summon" && slot>=0 && slot<2)
                DrawAimHandle(layout.Summon(slot),layout,mobileTouches);
            if(aiming!=null || mobileTouches.Attacking && mobileTouches.AttackAiming)
                DrawTouchCancel(layout,mobileTouches);
        }

        static void TouchDisc(Rect r,Color edge,bool pressed=false)
        {
            // A dark rim separates the key from both pale paving and water.
            Glass(r,new Color32(5,20,46,192),100);
            Glass(InsetBox(r,1),edge,100,pressed?3:1.5f);
            var inner=InsetBox(r,4.5f);
            if(pressed)Glass(inner,Opacity(edge,.36f),100);
            else if(r.width>=60)Glass(inner,Opacity(edge,.35f),100,1);
        }

        void DrawTouchPad(MobileBattleLayout layout, MobileTouchState state,bool extended=false)
        {
            var pad=layout.Pad;
            if(state.Steering)pad.center=state.StickCenter;
            var center=pad.center;
            var edge=new Color32(193,222,255,201);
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
            Glass(SkySquare(thumb,pad.width*.09f),state.Steering?Gilt:Ivory,100);

            var attack=layout.Attack;
            TouchDisc(attack,BattleGold,state.Attacking && state.AttackKind==0);
            var hub=attack.center;
            float s=attack.width/88;
            DrawMark(SkySquare(hub-Vector2.up*9*s,attack.width*.41f),Mark.Battle,state.Attacking?Ivory:BattleGold);
            SkyText(new Rect(hub.x-30,hub.y+11*s,60,18),"普攻",attack.width<64?10:13,Ivory,shadow:true);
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
            if(!extended)return;
            TouchDisc(layout.LastHit,edge,state.Attacking && state.AttackKind==1);
            TouchDisc(layout.Tower,edge,state.Attacking && state.AttackKind==2);
            BattleLabel(layout.LastHit,"补兵",dockBadge,Color.white);
            BattleLabel(layout.Tower,"推塔",dockBadge,Color.white);
        }

        void DrawTouchCancel(MobileBattleLayout layout, MobileTouchState state)
        {
            bool cancel=state.Dragging && !state.CanCast(layout) || state.Attacking && state.AttackCancel;
            if(cancel)
            {
                Glass(layout.Cancel,new Color32(128,17,36,246),100);
                Glass(layout.Cancel,new Color32(255,114,119,255),100,2.5f);
                Glass(MobileBattleLayout.Centered(layout.Cancel.center,layout.Cancel.width+6),
                    new Color32(255,74,92,183),100,1);
            }
            else TouchDisc(layout.Cancel,BattleRed);
            BattleLabel(layout.Cancel,cancel?"松开\n取消":"取消",cancel?(dockBadge??battleCenter):battleCenter,Color.white);
        }
    }
}
