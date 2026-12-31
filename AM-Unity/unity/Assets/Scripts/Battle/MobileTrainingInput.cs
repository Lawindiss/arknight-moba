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

        void DrawTouchDummyTraining(float width,float height)
        {
            PrepareBattleStyles();
            DeployFill(new Rect(0,0,width,62),BattlePaper);
            float step = (width-8)/6;
            Rect Item(int i) => new Rect(4+i*step,1,step-4,35);
            if (BattleButton(Item(0),"双人训练",true)) { OpenDuelSetup(); return; }
            var s = trainingState;
            bool hasDummy = s.DummyId != null;
            string skill = !s.QLearned ? "学习 Q" : s.QCooldown > 0 ? $"Q  {s.QCooldown:0.0}s" : "施放 Q";
            if (BattleButton(Item(1),skill))
            {
                if (!s.QLearned) PreviewOrder("learnQ");
                else if (hasDummy) PreviewOrder("skillQ");
                else notice = "先放置一个假人";
            }
            if (BattleButton(Item(2),hasDummy ? "普攻" : "近身假人")) PreviewOrder(hasDummy ? "attack" : "dummyAdd");
            if (BattleButton(Item(3),hasDummy ? "移动假人" : "点地放假人",previewAim))
            {
                previewMode = previewAim ? PreviewAim.None : PreviewAim.Dummy;
                notice = "";
            }
            if (BattleButton(Item(4),"移除假人") && hasDummy) PreviewOrder("dummyRemove");
            if (BattleButton(Item(5),"返回编成")) { CloseLocal(); return; }
            string hint = previewMode == PreviewAim.Dummy ? "点地放置假人，点取消中止" :
                !string.IsNullOrEmpty(notice) ? notice :
                hasDummy ? $"假人 HP {s.DummyHp:0.##}    累计伤害 {s.DamageDealt:0.##}    {lastHit}" :
                "拖动左侧摇杆移动。点近身假人开始练习，也可进入双人训练。";
            BattleLabel(new Rect(6,36,width-12,25),"陈  /  假人训练     " + hint,battleSmall,BattleWhite);
            var area = new Rect(0,62,width,Mathf.Max(1,height-62));
            TrainingViewport(area);
            battlefield.Overlay(area,"A",PreviewSeat,s.DummyId,false,PreviewClick,
                groundOnly:previewMode == PreviewAim.Dummy);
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
                }
                if (previewAim && duelSkillSlot>=0 && duelSkillSlot<3)
                    DrawAimHandle(layout.Skill(duelSkillSlot),layout,mobileTouches);
            }
            DrawMapTools(layout.Mini);
            if(!DuelAiming)DrawTouchPing(layout);
            if (DuelAiming) DrawTouchCancel(layout,mobileTouches);
        }
    }
}
