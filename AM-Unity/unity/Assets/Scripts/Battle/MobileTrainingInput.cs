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
            return new MobileBattleLayout(area,dock,duel ? DuelMini(area) : default);
        }

        void ReadTrainingTouches(bool duel)
        {
            var panel = TrainingPanel;
            var area = new Rect(0,62,panel.width,Mathf.Max(1,panel.height-62));
            int count = CollectTouches(panel.position);
            ApplyTrainingTouches(area,duel,touchSamples,count);
        }

        void ApplyTrainingTouches(Rect area, bool duel, BattleTouch[] samples, int count)
        {
            if (cancelMovement || mobileGate.Blocked || duel && (duelStore || !rulesDuel.Ready || rulesDuel.State.Ended))
            {
                battlefield?.CancelMapPing();
                EndTouchPan();
                mobileTouches.Reset(count > 0);
                return;
            }
            if (mobileTouches.CapturingSkill && (!duel || !previewAim || duelSkillSlot != mobileTouches.Slot))
                mobileTouches.DropSkill();
            var layout = TrainingLayout(area,duel);
            int skillCount = duel && DuelSkills != null ? 3 : 0;
            bool held=mobileTouches.CapturingSkill;
            var action=mobileTouches.Read(layout,samples,count,duel ? DuelAiming : previewAim,skillCount,allowPan:true,allowPings:true);
            ApplyTouchPan(area);
            if(HandleTouchPing(action,area,layout,true))return;
            if(lookingAtMap && (mobileTouches.NewStick || action==MobileAction.Attack || action==MobileAction.Aim))
                EndCameraGesture();
            switch (action)
            {
                case MobileAction.Aim:
                    DuelSkill(false,mobileTouches.Slot);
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
                    if (duel) DuelAttack();
                    else if (trainingState.DummyId != null) PreviewOrder("attack");
                    else notice = "先放置一个假人";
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
                DuelSkill(false,mobileTouches.Slot);
        }

        bool DuelTouchPointer(Rect area, out Vector2 point)
        {
            point = default;
            return previewAim && duelSkillSlot == mobileTouches.Slot && mobileTouches.CanCast(TrainingLayout(area,true)) &&
                battlefield.MobileAimPointer(area,rulesDuel.PlayerId,duelShapes[duelSkillSlot],mobileTouches.Delta,out point);
        }

        void DrawTouchDummyTraining(Rect area)
        {
            battlefield.Overlay(area,"A",PreviewSeat,trainingState.DummyId,false,PreviewClick,
                groundOnly:previewMode == PreviewAim.Dummy,touchControls:true);
            if (Event.current.type != EventType.Repaint) return;
            var layout = TrainingLayout(area,false);
            if(!previewAim)DrawTouchPing(layout);
            DrawTouchPad(layout,mobileTouches);
            if (previewAim) DrawTouchCancel(layout,mobileTouches);
        }

        void DrawDuelTouchControls(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            var layout = TrainingLayout(area,true);
            DrawTouchPad(layout,mobileTouches);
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
                    if (previewAim && i == duelSkillSlot) DrawAimHandle(rect);
                }
            }
            DrawMapTools(layout.Mini);
            if(!DuelAiming)DrawTouchPing(layout);
            if (DuelAiming) DrawTouchCancel(layout,mobileTouches);
        }
    }
}
