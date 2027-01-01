using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        Rect TrainingPanel => BattlePanelBounds(Screen.width / InterfaceScale, Screen.height / InterfaceScale);

        void TrainingViewport(Rect area)
        {
            var panel = TrainingPanel;
            float w = Screen.width / InterfaceScale, h = Screen.height / InterfaceScale;
            // GUI coordinates are panel-relative from the top. Camera rects
            // start at the bottom, including any asymmetric safe-area inset.
            battlefield.Viewport(new Rect((panel.x + area.x) / w, 1 - (panel.y + area.yMax) / h,
                area.width / w, area.height / h));
        }

        void InterruptTrainingControls()
        {
            ResetTouchAttack();
            previousClockTime = ClockTime();
            previewMode = PreviewAim.None;
            duelAimedSlot = -1;
            if (!movement.Read(Vector2.zero,Time.unscaledTime,false,true)) return;
            if (rulesDuel == null) rulesTraining.Move(PreviewSeat,0,0);
            else if (rulesDuel.Ready && !rulesDuel.State.Ended)
                rulesDuel.Submit(new BattleOrder { type = "move" });
        }

        MobileBattleLayout TrainingLayout(Rect area, bool duel)
        {
            var dock = duel && rulesDuel.Loadout != null ? DuelHotbar(area) : new Rect(0,area.yMax,area.width,0);
            return new MobileBattleLayout(area,dock,duel ? DuelMini(area) : default,false,SavedTouchButtons);
        }

        void ReadTrainingTouches(bool duel)
        {
            var panel = TrainingPanel;
            var area = new Rect(0,62,panel.width,Mathf.Max(1,panel.height-62));
            int count = CollectTouches(panel.position);
            ApplyTrainingTouches(area,duel,touchSamples,count);
        }

        bool pendingDuelTap;

        void BeginDuelTouch()
        {
            int index=mobileTouches.Slot;
            // Learning and instant skills commit on release so a hold can inspect them.
            pendingDuelTap=DuelSkills.Ranks[index]==0 || rulesDuel.Self.Eyja!=null && index!=1;
            if (pendingDuelTap)
            {
                previewMode=PreviewAim.None;
                duelAimedSlot=-1;
                return;
            }
            DuelSkill(false,index);
            if (!previewAim) mobileTouches.InspectSkill();
        }

        void ApplyTrainingTouches(Rect area, bool duel, BattleTouch[] samples, int count)
        {
            if (cancelMovement || mobileGate.Blocked || duel && (duelStore || !rulesDuel.Ready || rulesDuel.State.Ended))
            {
                battlefield?.CancelMapPing();
                EndTouchPan();
                mobileTouches.Reset(count > 0);
                ResetTouchAttack();
                return;
            }
            if (mobileTouches.CapturingSkill && (!duel || DuelSkills==null ||
                !pendingDuelTap && !mobileTouches.InspectOnly && (!previewAim || duelSkillSlot != mobileTouches.Slot)))
                mobileTouches.DropSkill();
            var layout = TrainingLayout(area,duel);
            int skillCount = duel && DuelSkills != null ? 3 : 0;
            bool held=mobileTouches.CapturingSkill;
            var me=battlefield.AttackSource(duel ? rulesDuel.PlayerId : PreviewSeat);
            var action=mobileTouches.Read(layout,samples,count,duel ? DuelAiming : previewAim,skillCount,
                allowPan:true,allowPings:true,attackGestures:true,
                portraits:duel && me?.alive==true ? battlefield.Portraits : null);
            if (attackLock != null && battlefield.LockedEnemy(me,attackLock) == null) ClearAttackLock();
            if (action != MobileAction.Attack && action != MobileAction.None) ResetTouchAttack();
            if (action == MobileAction.Attack && mobileTouches.AttackStarted) queuedTouchTarget = null;
            if (action == MobileAction.None && !previewAim && (!duel || !DuelAiming)) RetryTouchAttack(me);
            ApplyTouchPan(area);
            if(HandleTouchPing(action,area,layout,true))return;
            if(lookingAtMap && (mobileTouches.NewStick || action==MobileAction.Attack || action==MobileAction.Aim))
                EndCameraGesture();
            if (held && !mobileTouches.CapturingSkill && pendingDuelTap)
            {
                pendingDuelTap=false;
                if (action==MobileAction.None || action==MobileAction.Cast) DuelSkill(false,mobileTouches.Slot);
                action=MobileAction.None;
            }
            switch (action)
            {
                case MobileAction.Aim:
                    BeginDuelTouch();
                    break;
                case MobileAction.Cancel:
                    previewMode = PreviewAim.None;
                    duelAimedSlot = -1;
                    break;
                case MobileAction.Cast:
                    if (duel && DuelTouchPointer(area,out var aim) &&
                        battlefield.IssuePoint(area,aim,rulesDuel.Team,false,DuelPoint,false,true)) break;
                    previewMode = PreviewAim.None;
                    break;
                case MobileAction.Attack:
                    previewMode = PreviewAim.None;
                    duelAimedSlot = -1;
                    if (!duel && trainingState.DummyId == null) { ResetTouchAttack(); notice = "先放置一个假人"; }
                    else ReadTouchAttack(me);
                    break;
                case MobileAction.Minimap:case MobileAction.Zoom:case MobileAction.Follow:
                    TouchMapAction(action,layout);
                    break;
                case MobileAction.Field:
                    if (duel) battlefield.TouchPoint(area,mobileTouches.Point,rulesDuel.Team,false,DuelPoint,DuelAiming);
                    else battlefield.TouchPoint(area,mobileTouches.Point,"A",false,PreviewClick,previewMode == PreviewAim.Dummy);
                    break;
            }
            if(held && !mobileTouches.CapturingSkill &&
                mobileTouches.ReadSkillPress(layout,samples,count,skillCount,false,false,Time.unscaledTime)==MobileAction.Aim)
                BeginDuelTouch();
        }

        bool DuelTouchPointer(Rect area, out Vector2 point)
        {
            point = default;
            return previewAim && duelSkillSlot == mobileTouches.Slot && mobileTouches.CanCast(TrainingLayout(area,true)) &&
                battlefield.MobileAimPointer(area,rulesDuel.PlayerId,duelShapes[duelSkillSlot],mobileTouches.Delta,out point);
        }

        void DrawTrainingPad(MobileBattleLayout layout,string self)
        {
            DrawTouchPad(layout,mobileTouches);
            if (!mobileTouches.AttackAiming)
                battlefield.DrawTouchAttackClock(layout.Attack,battlefield.AttackSource(self),queuedTouchTarget != null);
        }

        void DrawTouchDummyTraining(Rect area)
        {
            battlefield.Overlay(area,"A",PreviewSeat,trainingState.DummyId,false,PreviewClick,
                groundOnly:previewMode == PreviewAim.Dummy,touchControls:true,
                attackStick:ShowAttackGuide ? mobileTouches.AttackDrag : (Vector2?)null);
            if (Event.current.type != EventType.Repaint) return;
            var layout = TrainingLayout(area,false);
            if(!previewAim)DrawTouchPing(layout);
            DrawTrainingPad(layout,PreviewSeat);
            if (previewAim) DrawTouchCancel(layout,mobileTouches);
        }

        void DrawDuelTouchControls(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            var layout = TrainingLayout(area,true);
            DrawTrainingPad(layout,rulesDuel.PlayerId);
            DrawTouchPortraits(battlefield.AttackSource(rulesDuel.PlayerId));
            var skills = DuelSkills;
            if (skills != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    var rect = layout.Skill(i);
                    DrawTouchSkill(rect,duelHero,i);
                    if (!skills.CanCast[i]) Glass(rect,new Color32(5,18,28,155));
                    if (skills.Cooldowns[i] > 0)
                        BattleLabel(rect,Math.Ceiling(skills.Cooldowns[i]).ToString("0"),battleCenter,Color.white);
                    else if (skills.Ranks[i] == 0)
                        BattleLabel(rect,skills.CanLearn[i] ? "学习" : "未学习",battleKey,skills.CanLearn[i] ? DockMint : Color.white);
                }
                if (previewAim && duelSkillSlot>=0 && duelSkillSlot<3)
                    DrawAimHandle(layout.Skill(duelSkillSlot),layout,mobileTouches);
            }
            DrawMapTools(layout.Mini);
            if(!DuelAiming)DrawTouchPing(layout);
            if (DuelAiming) DrawTouchCancel(layout,mobileTouches);
            if (mobileTouches.ShowingDescription && !duelStore)
                DrawSkillDescription(duelHero,mobileTouches.Slot,null,layout.Safe,layout.Safe.center.y+32);
        }
    }
}
