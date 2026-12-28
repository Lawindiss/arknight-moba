using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        bool CanTouchAttack(Unit me,Actor actor)
        {
            var u=actor.unit;
            if(me==null || !me.alive || me.range<=0 || !SkillVisible(actor) ||
                !EnemyTarget(u,me.team,false) || !CanCatchCamp(me,u))return false;
            float reach=AttackReach(me);
            return (SkillPosition(u)-SkillPosition(me)).sqrMagnitude<=reach*reach;
        }

        internal Unit LockedEnemy(Unit me,string id)=>
            id!=null && actors.TryGetValue(id,out var actor) && CanTouchAttack(me,actor)?actor.unit:null;

        // The radius selects near/far units on the same ray. Measure angle
        // in screen space, including the camera's vertical foreshortening.
        internal Unit TouchAttackTarget(Unit me,int button,Vector2 drag,string focus)
        {
            if(me==null || !me.alive || me.range<=0)return null;
            attackRangeUntil=Time.unscaledTime+.2f;
            float reach=AttackReach(me);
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
                if(button==1 && u.kind!="minion" && u.kind!="camp" && u.kind!="crab")continue;
                if(button==2 && !building)continue;
                float value=button==1?u.hp/Mathf.Max(1,u.maxHp):v.magnitude/reach;
                if(directed)
                {
                    float dot=Vector2.Dot(aim,new Vector2(v.x,v.y*pitch).normalized);
                    if(dot<.7f)continue;
                    value=3*(1-dot)+Mathf.Abs(value-distance);
                    if(u.id==focus)value-=.045f;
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

        // Only draw a direction while choosing a target. The HUD already
        // marks the selected unit, so no second ring or heavy keyline here.
        void DrawTouchAttackPointer(Rect area,string self,Vector2 stick)
        {
            if(!actors.TryGetValue(self,out var source) || !source.unit.alive)return;
            var drag=stick*(52/MobileTouchState.AttackRadius);
            var offset=MobileTouchState.GroundOffset(drag,AttackReach(source.unit),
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
        string touchFocus,attackLock;
        // A held drag may acquire a lock before the finger is lifted.
        bool ShowAttackGuide=>mobileTouches.Attacking && mobileTouches.AttackAiming &&
            !mobileTouches.AttackCancel && (attackLock==null || touchFocus!=attackLock);
        Vector2 focusDrag;
        float attackReadyAt;
        bool firedThisPress;
        float lastTouchShot=float.NegativeInfinity;
        // A short tap may end during the last replicated cooldown frame. Keep
        // exactly that visible target for one input window, never a chase.
        string queuedTouchTarget;
        float queuedTouchUntil,queuedTouchClock;
        const float TouchBuffer=.16f, TouchAimDelay=.085f;

        void RetryTouchAttack(Unit me)
        {
            if(queuedTouchTarget==null)return;
            string id=queuedTouchTarget;
            queuedTouchTarget=null;
            if(me==null || !me.alive || me.stun>0 || aiming!=null || Time.unscaledTime>queuedTouchUntil ||
                localView.time>queuedTouchClock || mobileTouches.CapturingSkill)return;
            var enemy=battlefield.LockedEnemy(me,id);
            if(enemy==null)return;
            if(me.basicAttackCd199>1e-8f || me.attack188?.phase=="windup")
            {
                queuedTouchTarget=id;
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
                attackReadyAt=Time.unscaledTime+TouchAimDelay;
                firedThisPress=false;
                focusDrag=Vector2.zero;
                touchFocus=attackLock;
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
                    if(enemy?.id!=touchFocus)attackReadyAt=Time.unscaledTime+TouchAimDelay;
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
                enemy=battlefield.LockedEnemy(me,attackLock) ??
                    battlefield.TouchAttackTarget(me,0,Vector2.zero,touchFocus);
                touchFocus=enemy?.id;
            }
            if(input.AttackReleased?firedThisPress:Time.unscaledTime<attackReadyAt)return;
            if(enemy!=null)FireAt(me,enemy,input.AttackReleased);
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

        void FireAt(Unit me,Unit enemy,bool buffer=false)
        {
            if(me.basicAttackCd199>1e-8f || me.attack188?.phase=="windup")
            {
                lastTouchShot=float.NegativeInfinity;
                if(buffer && me.basicAttackCd199<=TouchBuffer)
                {
                    queuedTouchTarget=enemy.id;
                    queuedTouchUntil=Time.unscaledTime+TouchBuffer+.06f;
                    queuedTouchClock=localView.time+TouchBuffer+.06f;
                }
                return;
            }
            if(localView.time-lastTouchShot<.075f)return;
            queuedTouchTarget=null;
            firedThisPress=true;
            lastTouchShot=localView.time;
            selected=enemy.id;
            var move=mobileTouches.Move;
            Order(new BattleOrder{type="attack",action="cursorAttack",target=enemy.id,
                p=new Point{x=enemy.x,z=enemy.z},resumeMove=move!=Vector2.zero});
            // The server buffers a movement order during a protected windup.
            // Send the current stick immediately even if the heartbeat isn't due.
            if(move!=Vector2.zero)Order(new BattleOrder{type="move",x=move.x,z=move.y});
        }
    }
}
