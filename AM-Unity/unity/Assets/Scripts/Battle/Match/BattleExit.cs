using UnityEngine;

namespace AshLan
{
    // A release only counts for the finger which began on that action. Sliding
    // out, adding a second finger or losing focus invalidates the entire press.
    internal struct BattleExitPress
    {
        internal const float Duration = .8f;
        internal enum Action { None, Stay, Leave }
        Action pressed;
        Rect target;
        int pointer;
        float started;

        public float Progress(float now) => pressed == Action.Leave
            ? Mathf.Clamp01((now - started) / Duration) : 0;

        public Action Read(int id, TouchPhase phase, Vector2 point, float now, Rect stay, Rect leave)
        {
            if (phase == TouchPhase.Began)
            {
                this = default;
                if (stay.Contains(point)) { pressed = Action.Stay; target = stay; }
                else if (leave.Contains(point)) { pressed = Action.Leave; target = leave; }
                pointer = id;
                started = now;
                return Action.None;
            }
            if (pressed == Action.None) return Action.None;
            if (id != pointer || phase == TouchPhase.Canceled || !target.Contains(point) ||
                target != (pressed == Action.Stay ? stay : leave))
            {
                this = default;
                return Action.None;
            }
            if (phase != TouchPhase.Ended) return Action.None;
            var result = pressed == Action.Stay || Progress(now) >= 1 ? pressed : Action.None;
            this = default;
            return result;
        }
    }

    public sealed partial class LanClient
    {
        enum ExitDestination { None, Deployment, DuelSetup, DummyTraining, LanesMenu }
        ExitDestination exitDestination;
        BattleExitPress exitPress;
        int exitOpenedFrame = -1, exitClosedFrame = -1;
        bool webLeaving;
        bool ExitPromptOpen => exitDestination != ExitDestination.None;
        bool BlockBattleInput => ExitPromptOpen || webLeaving || exitClosedFrame == Time.frameCount;
        bool LiveNetworkMatch => JoinedRoom || (rulesDuel != null && rulesDuel.Role != DuelRole.Local);
        bool MatchEnded => !string.IsNullOrEmpty(localView?.winner) || rulesDuel?.State?.Ended == true || lanes?.Finished == true;

        void RequestBattleExit(ExitDestination destination = ExitDestination.Deployment)
        {
            if (BlockBattleInput || busy) return;
            if (MatchEnded)
            {
                FinishBattleExit(destination);
                return;
            }
            exitOpenedFrame = Time.frameCount;
            exitDestination = destination;
            exitPress = default;
            SwitchPanel(BattlePanel.None);
            DismissDesktopAim(Time.frameCount);
            ResetCursorAttack();
            pendingPetSkill = -1;
            battlefield?.CancelMapPing();
            EndCameraGesture();
            mobileTouches.Reset(Input.touchCount > 0);
            ResetTouchAttack();
            if (rulesTraining != null) InterruptTrainingControls();
            else if (movement.Read(Vector2.zero, Time.unscaledTime, false, true))
                Order(new BattleOrder { type = "move" });
        }

        void ClearBattleExit()
        {
            exitPress = default;
            exitDestination = ExitDestination.None;
            webLeaving = false;
        }

        void ResolveBattleExit(BattleExitPress.Action action)
        {
            if (!ExitPromptOpen || action == BattleExitPress.Action.None) return;
            var target = exitDestination;
            ClearBattleExit();
            // Escape and touch-up can also be delivered through IMGUI later
            // this frame. They must not reach a hotkey, the map or the lobby.
            exitClosedFrame = Time.frameCount;
            mobileTouches.Reset(Input.touchCount > 0);
            if (action == BattleExitPress.Action.Leave && !busy)
                FinishBattleExit(target);
        }

        void FinishBattleExit(ExitDestination target)
        {
            if (target == ExitDestination.LanesMenu) LeaveLanes();
            else if (target == ExitDestination.DuelSetup) OpenDuelSetup();
            else if (target == ExitDestination.DummyTraining) ResumeRulesTraining();
            else
            {
                webLeaving = room != null;
                ExitBattle();
            }
        }

        readonly struct ExitLayout
        {
            public readonly Rect box, stay, leave;
            public ExitLayout(Rect safe)
            {
                float w = Mathf.Min(390, safe.width - 24), h = Mathf.Min(186, safe.height - 12);
                box = new Rect(Mathf.Floor(safe.center.x - w/2), Mathf.Floor(safe.center.y - h/2), w, h);
                float half = (w - 48) / 2;
                leave = new Rect(box.x + 18, box.yMax - 61, half, 43);
                stay = new Rect(leave.xMax + 12, leave.y, half, 43);
            }
        }

        void PollBattleExit()
        {
            if (!ExitPromptOpen) return;
            if (MatchEnded || Input.GetKeyDown(KeyCode.Escape))
            {
                ResolveBattleExit(BattleExitPress.Action.Stay);
                return;
            }
            if (!Application.isMobilePlatform) return;
            // Use real phases on Android. A synthesized MouseUp after a system
            // gesture must never confirm a canceled long press.
            if (mobileGate.Blocked || Input.touchCount != 1) { exitPress = default; return; }
            float scale = InterfaceScale;
            var layout = new ExitLayout(MobileSafe(new Rect(0, 0, Screen.width/scale, Screen.height/scale)));
            var finger = Input.GetTouch(0);
            var point = MobileBattleLayout.ToGui(finger.position, Screen.height, scale);
            ResolveBattleExit(exitPress.Read(finger.fingerId, finger.phase, point, Time.realtimeSinceStartup,
                layout.stay, layout.leave));
        }

        bool LeaveButton(Rect rect, string label)
        {
            bool pressed=GUI.Button(rect,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return pressed;
            PrepareDock();
            bool hover=GUI.enabled && !TouchInterface && rect.Contains(Event.current.mousePosition);
            DeployFill(rect,hover?LobbyRed:Opacity(LobbyRed,.40f));
            Glass(rect,Opacity(BattleRed,.55f),0,1);
            BattleLabel(rect,label,dockBadge,hover?Ivory:BattleRed);
            return pressed;
        }

        static readonly string HoldCaption = "按住 " +
            BattleExitPress.Duration.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " 秒";
        static readonly string LeaveCaption = HoldCaption + "离开", DisbandCaption = HoldCaption + "解散";
        GUIStyle exitTitle, exitText, exitTag;

        void DrawBattleExit(float width, float height)
        {
            var screen = new Rect(0, 0, width, height);
            var layout = new ExitLayout(MobileSafe(screen));
            var box = layout.box;
            var e = Event.current;
            if (e.type != EventType.Repaint)
            {
                if (e.type == EventType.MouseLeaveWindow) exitPress = default;
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && exitOpenedFrame != Time.frameCount)
                    ResolveBattleExit(BattleExitPress.Action.Stay);
                if (!Application.isMobilePlatform && e.isMouse && e.button == 0)
                {
                    var phase = e.type == EventType.MouseDown ? TouchPhase.Began :
                        e.type == EventType.MouseUp ? TouchPhase.Ended : TouchPhase.Moved;
                    ResolveBattleExit(exitPress.Read(0, phase, e.mousePosition, Time.realtimeSinceStartup,
                        layout.stay, layout.leave));
                }
                if (e.isMouse || e.isKey || e.type == EventType.ScrollWheel) e.Use();
                return;
            }
            exitTitle ??= TerminalText(22, Color.white, true);
            exitText ??= DeployStyle(13, new Color32(210, 224, 233, 255));
            exitTag ??= TerminalText(11, BattleGold, true);
            PrepareDock();
            DeployFill(screen, new Color32(1, 9, 26, 169));
            Glass(new Rect(box.x, box.y + 5, box.width, box.height), new Color32(0, 5, 14, 105), 3);
            DeployFill(box,BattlePaper);
            SkySurface(box);
            DeployFill(new Rect(box.x,box.y,box.width,3),BattleRed);
            float x = box.x + 19;
            if (webLeaving)
            {
                GUI.Label(new Rect(x, box.y, box.width-38, box.height), "正在离开房间…", exitTitle);
                return;
            }
            bool net = LiveNetworkMatch;
            bool host = nativeRoom?.Host == true || rulesDuel?.Role == DuelRole.Host;
            bool training = rulesTraining != null || options.training;
            string question = host ? "确定解散房间？" : net ? "确定离开对局？" :
                lanes != null ? "结束兵线推演？" : training ? "结束本次训练？" : "结束本次演习？";
            string warning = host ? "你是房主。离开后房间将解散，其他玩家也会断开连接。" :
                net ? "离开后将断开当前连接。其他玩家的对局可能仍会继续。" :
                exitDestination == ExitDestination.DuelSetup ? "将返回训练房，本轮对战无法继续。" :
                lanes != null ? "将返回训练菜单，本次推演进度不会保留。" :
                "将返回大厅，本局进度无法恢复。";
            bool interrupted=rulesDuel?.Paused==true;
            if(net || interrupted)
                Glass(new Rect(x+2,box.y+17,9,9),interrupted?BattleRed:ReadyGreen,5);
            else
            {
                DeployFill(new Rect(x+1,box.y+16,4,10),Gilt);
                DeployFill(new Rect(x+8,box.y+16,4,10),Gilt);
            }
            string state = interrupted ? "连接已中断" : net ? "联机对局仍在进行" : "已暂停";
            GUI.Label(new Rect(x+24, box.y+10, box.width-61, 22), state, exitTag);
            GUI.Label(new Rect(x, box.y+34, box.width-38, 34), question, exitTitle);
            GUI.Label(new Rect(x, box.y+69, box.width-38, layout.stay.y-box.y-77), warning, exitText);
            float progress = exitPress.Progress(Time.realtimeSinceStartup);
            var leave = layout.leave;
            ActionPlate(leave,2,false);
            if (progress > 0)
            {
                float w=(leave.width-4)*progress;
                DeployFill(new Rect(leave.x+2,leave.y+2,w,leave.height-4),Opacity(BattleRed,.26f));
                DeployFill(new Rect(leave.x+2,leave.yMax-4,w,3),BattleRed);
            }
            string ready=host?"松开确认解散":"松开确认离开";
            BattleLabel(leave,progress>=1?ready:progress>0?"继续按住…":
                host?DisbandCaption:LeaveCaption,dockTime,progress>0?Ivory:new Color32(255,201,193,255));
            SkyCommand(layout.stay,training?"继续训练":"继续对局",true,16,true);
        }
    }
}
