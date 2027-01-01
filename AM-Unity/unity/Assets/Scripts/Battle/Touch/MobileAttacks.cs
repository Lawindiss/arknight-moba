using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal Unit AttackSource(string id) =>
            id!=null && seen.Contains(id) && actors.TryGetValue(id,out var actor)?actor.unit:null;

        bool CanTouchAttack(Unit me,Actor actor)
        {
            var u=actor.unit;
            if(me==null || !me.alive || me.range<=0 || !SkillVisible(actor) ||
                !BasicEnemy123(u,me.team,false) || !CanCatchCamp(me,u))return false;
            float reach=AttackReach(me,u);
            return (SkillPosition(u)-SkillPosition(me)).sqrMagnitude<=reach*reach;
        }

        internal Unit LockedEnemy(Unit me,string id)=>
            id!=null && actors.TryGetValue(id,out var actor) && CanTouchAttack(me,actor)?actor.unit:null;

        internal Unit AutomaticTouchTarget(Unit me,string focus,string dragLock)
        {
            var priority=LockedEnemy(me,PortraitLock) ?? LockedEnemy(me,dragLock);
            if(priority==null)return TouchAttackTarget(me,0,Vector2.zero,focus);
            attackRangeUntil=Time.unscaledTime+.2f;
            return priority;
        }

        // The radius selects near/far units on the same ray. Measure angle
        // in screen space, including the camera's vertical foreshortening.
        internal Unit TouchAttackTarget(Unit me,int button,Vector2 drag,string focus)
        {
            if(me==null || !me.alive || me.range<=0)return null;
            attackRangeUntil=Time.unscaledTime+.2f;
            float reach=Mathf.Max(AttackReach(me),me.rayMarkedReachP0);
            bool directed=button==0 && drag!=Vector2.zero;
            float distance=Mathf.Clamp01(drag.magnitude/MobileTouchState.AttackRadius);
            var aim=new Vector2(drag.x,-drag.y).normalized;
            float pitch=Mathf.Abs((viewAngle*Vector3.forward).y);
            float score=float.PositiveInfinity;
            Unit best=null;
            foreach(var actor in actors.Values)
            {
                var u=actor.unit;
                if(!CanTouchAttack(me,actor))continue;
                var v=SkillPosition(u)-SkillPosition(me);
                bool building=u.kind=="tower" || u.kind=="base";
                if(button==1 && u.kind!="minion" && u.kind!="camp" && u.kind!="crab" && u.kind!="trialChest")continue;
                if(button==2 && !building)continue;
                // A nearly empty boss health bar can still have hundreds
                // more HP than a nearby last hit. Compare remaining points.
                float value=button==1?u.hp+Mathf.Max(0,u.shield):v.magnitude/reach;
                if(directed)
                {
                    float dot=Vector2.Dot(aim,new Vector2(v.x,v.y*pitch).normalized);
                    if(dot<.7f)continue;
                    value=3*(1-dot)+Mathf.Abs(value-distance);
                    if(u.id==focus)value-=.07f;
                }
                else
                {
                    if(button==0)value+=u.kind=="hero"?0:building?4:2;
                    if(button!=1 && u.id==focus)value-=1.2f;
                }
                if(value>score || value==score && best!=null && string.CompareOrdinal(u.id,best.id)>=0)continue;
                score=value;best=u;
            }
            return best;
        }

        internal void DrawTouchAttackClock(Rect button,Unit me,bool queued)
        {
            if(me==null || !me.alive || me.Rider125)return;
            float progress=AttackProgress(me,lastAnimatedElapsed);
            if(progress>=1 && !queued)return;
            float radius=button.width*.5f-5.5f;
            var center=button.center;
            var lit=queued?AimAmber:HitBlue;
            var track=Opacity(AimShade,.85f);
            BeginIndicator();
            try
            {
                var last=center-Vector2.up*radius;
                for(int i=1;i<=48;i++)
                {
                    float a=i*Mathf.PI/24;
                    var next=center+new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*radius;
                    Stroke(last,next,4,track);
                    if(i<=48*progress)Stroke(last,next,queued?3:2.5f,lit);
                    last=next;
                }
            }
            finally { GL.End();GL.PopMatrix(); }
        }

        // Only draw a direction while choosing a target. The HUD already
        // marks the selected unit, so no second ring or heavy keyline here.
        void DrawTouchAttackPointer(Rect area,string self,Vector2 stick)
        {
            if(!actors.TryGetValue(self,out var source) || !source.unit.alive)return;
            var drag=stick*(52/MobileTouchState.AttackRadius);
            var offset=MobileTouchState.GroundOffset(drag,Mathf.Max(AttackReach(source.unit),source.unit.rayMarkedReachP0),
                Mathf.Abs((viewAngle*Vector3.forward).y));
            var origin=source.root.transform.position;
            var start=ActorPoint(area,source,0);
            var end=GroundScreen(area,origin.x+offset.x,origin.z+offset.y);
            BeginIndicator();
            try { AimArrow(start,end); }
            finally { GL.End();GL.PopMatrix(); }
        }
    }

    public sealed partial class LanClient
    {
        string touchFocus,attackLock,autoFocus;
        // A held drag may acquire a lock before the finger is lifted.
        bool ShowAttackGuide=>mobileTouches.Attacking && mobileTouches.AttackAiming &&
            !mobileTouches.AttackCancel && (attackLock==null || touchFocus!=attackLock);
        Vector2 focusDrag;
        float attackReadyAt;
        bool firedThisPress;
        float lastTouchShot=float.NegativeInfinity;
        // Explicit orders stay bound to the touched target. Only an ordinary
        // attack with a portrait preference can re-evaluate at release time.
        string queuedTouchTarget;
        bool queuedAuto,queuedPortrait;
        int queuedTouchKind;
        float queuedTouchUntil,queuedTouchClock;
        const float TouchBuffer=.20f, TouchAimDelay=.06f, TouchSwitchDelay=.04f;

        void RetryTouchAttack(Unit me)
        {
            if(queuedTouchTarget==null)return;
            string id=queuedTouchTarget;
            queuedTouchTarget=null;
            if(me==null || !me.alive || me.stun>0 || aiming!=null || Time.unscaledTime>queuedTouchUntil ||
                battlefield.SnapshotTime>queuedTouchClock || mobileTouches.CapturingSkill)return;
            var enemy=queuedAuto && (queuedPortrait || battlefield.PortraitLock!=null)
                ?AutoTouchEnemy(me):battlefield.LockedEnemy(me,id);
            if(enemy==null)return;
            if(me.basicAttackCd199>1e-8f || me.attack188?.phase=="windup")
            {
                queuedTouchTarget=enemy.id;
                return;
            }
            FireAt(me,enemy);
        }
        void ClearAttackLock()
        {
            if(attackLock!=null && selected==attackLock)selected=null;
            attackLock=null;
        }

        void ResetTouchAttack(bool unlock=true)
        {
            queuedTouchTarget=null;
            mobileTouches.ReleaseAttack();
            touchFocus=null;
            if(unlock)ClearAttackLock();
        }

        Unit AutoTouchEnemy(Unit me)
        {
            // Keep the normal focus bonus separate so unlocking during a held
            // attack doesn't keep favouring the old portrait.
            var enemy=battlefield.AutomaticTouchTarget(me,autoFocus,attackLock);
            if(enemy==null || enemy.id!=battlefield.PortraitLock)autoFocus=enemy?.id;
            return enemy;
        }

        void ReadTouchAttack(Unit me)
        {
            var input=mobileTouches;
            if(me==null || !me.alive || me.stun>0){ResetTouchAttack();return;}
            if(input.AttackKind!=0)
            {
                ClearAttackLock();
                TouchFire(me);
                return;
            }
            if(input.AttackStarted)
            {
                // A quick tap fires on release. Allow time for a drag before
                // firing the first automatic shot at a default target.
                attackReadyAt=Time.unscaledTime+(attackLock==null?TouchAimDelay:TouchSwitchDelay);
                firedThisPress=false;
                focusDrag=Vector2.zero;
                touchFocus=autoFocus=attackLock;
            }
            if(input.AttackCancel)
            {
                touchFocus=null;
                focusDrag=Vector2.zero;
                if(input.AttackReleased){ClearAttackLock();selected=null;}
                return;
            }
            Unit enemy;
            if(input.AttackAiming)
            {
                var drag=Vector2.ClampMagnitude(input.AttackDrag,MobileTouchState.AttackRadius);
                // Keep following the chosen unit through a crowd until the
                // thumb moves again. Small touch jitter must not change targets.
                bool moved=(drag-focusDrag).sqrMagnitude>=4*4;
                enemy=moved?null:battlefield.LockedEnemy(me,touchFocus);
                if(enemy==null)
                {
                    enemy=battlefield.TouchAttackTarget(me,0,drag,touchFocus);
                    focusDrag=drag;
                    if(enemy?.id!=touchFocus)attackReadyAt=Time.unscaledTime+TouchSwitchDelay;
                }
                touchFocus=enemy?.id;
                if(input.AttackReleased || Time.unscaledTime>=attackReadyAt)
                {
                    ClearAttackLock();
                    attackLock=touchFocus;
                    if(attackLock==null)selected=null;
                }
            }
            else
            {
                enemy=AutoTouchEnemy(me);
                touchFocus=enemy?.id;
            }
            if(input.AttackReleased?firedThisPress:Time.unscaledTime<attackReadyAt)return;
            if(enemy!=null)FireAt(me,enemy,input.AttackReleased,!input.AttackAiming);
        }

        void TouchFire(Unit me,string explicitId=null)
        {
            if(me==null || !me.alive || me.stun>0 || aiming!=null){ResetTouchAttack();return;}
            var enemy=explicitId==null?battlefield.TouchAttackTarget(me,mobileTouches.AttackKind,Vector2.zero,touchFocus)
                :battlefield.LockedEnemy(me,explicitId);
            if(explicitId!=null && enemy!=null)ClearAttackLock();
            touchFocus=enemy?.id;
            if(enemy!=null)FireAt(me,enemy,explicitId!=null || mobileTouches.AttackStarted);
        }

        void FireAt(Unit me,Unit enemy,bool buffer=false,bool automatic=false)
        {
            if(me.basicAttackCd199>1e-8f || me.attack188?.phase=="windup")
            {
                lastTouchShot=float.NegativeInfinity;
                if(buffer && me.basicAttackCd199<=TouchBuffer)
                {
                    queuedTouchTarget=enemy.id;
                    queuedAuto=automatic;
                    queuedPortrait=battlefield.PortraitLock!=null;
                    queuedTouchKind=mobileTouches.AttackKind;
                    queuedTouchUntil=Time.unscaledTime+TouchBuffer+.08f;
                    queuedTouchClock=battlefield.SnapshotTime+TouchBuffer+.08f;
                }
                return;
            }
            if(battlefield.SnapshotTime-lastTouchShot<.075f)return;
            queuedTouchTarget=null;
            firedThisPress=true;
            lastTouchShot=battlefield.SnapshotTime;
            var move=mobileTouches.Move;
            if(rulesTraining!=null && rulesDuel==null){PreviewOrder("cursorAttack");return;}
            var order=new BattleOrder{type="attack",action="cursorAttack",target=enemy.id,
                p=new Point{x=enemy.x,z=enemy.z},resumeMove=move!=Vector2.zero};
            if(rulesDuel!=null){DuelOrder(order);return;}
            // The portrait supplies its own live marker while in reach.
            selected=automatic && enemy.id==battlefield.PortraitLock?null:enemy.id;
            Order(order);
            // Put the current stick behind the attack in the same FIFO. Record
            // the sample so the general movement poll doesn't send it twice.
            if(move!=Vector2.zero)
            {
                RecordAttackStick(move,room==null && (nativeRoom==null || nativeRoom.Host));
                Order(new BattleOrder{type="move",x=move.x,z=move.y});
            }
        }

        void RecordAttackStick(Vector2 move,bool authority)
        {
            movement.RefreshHeldDirection();
            movement.Read(move,Time.unscaledTime,authority,false);
        }
    }
}
