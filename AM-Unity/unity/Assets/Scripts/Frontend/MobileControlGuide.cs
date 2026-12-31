using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
#if UNITY_STANDALONE_WIN
        // The desktop smoke test captures the mobile page with the same GUI scale.
        bool touchLayoutSmoke;
        Vector2 lessonTipPixel;
        bool TouchInterface => Application.isMobilePlatform || touchLayoutSmoke;
#else
        bool TouchInterface => Application.isMobilePlatform;
#endif
        bool showKeyboardSettings;
        readonly MobileTouchState lessonTouch = new MobileTouchState();
        int lessonSlot = -1;
        Vector2 lessonPosition, lessonAim;
        string lessonFeedback;
        float lessonUntil;

        void ResetTouchLesson()
        {
            showKeyboardSettings = false;
            lessonTouch.Reset();
            lessonSlot = -1;
            lessonPosition = lessonAim = Vector2.zero;
            lessonFeedback = null;
        }

        void AcceptTouchLesson()
        {
            // The choice is only a fallback for a physical keyboard. Do not
            // replace an existing preference just because the guide was opened.
            SaveControls(NeedsControlSetup ? "ark" : SavedControls);
        }

        void LessonMessage(string message, Vector2 aim = default)
        {
            lessonFeedback = message;
            lessonAim = aim;
            lessonUntil = Time.unscaledTime + 1.15f;
            lessonSlot = -1;
        }

        void UpdateTouchLesson(MobileBattleLayout layout, BattleTouch[] samples, int count)
        {
            switch (lessonTouch.Read(layout, samples, count, lessonSlot >= 0))
            {
                case MobileAction.Aim:
                    lessonSlot = lessonTouch.Slot;
                    break;
                case MobileAction.Cancel:
                    LessonMessage("已取消施法");
                    break;
                case MobileAction.Cast:
                    LessonMessage("已释放技能 " + SkillKeys[lessonSlot], lessonTouch.Delta);
                    break;
                case MobileAction.Attack:
                    LessonMessage("已发出普攻指令");
                    break;
                case MobileAction.Field:
                    if (lessonSlot >= 0) LessonMessage("已释放技能 " + SkillKeys[lessonSlot],
                        lessonTouch.Point - LessonOrigin(layout));
                    break;
            }
            var move = lessonTouch.Move;
            lessonPosition += new Vector2(move.x, -move.y) * (85 * Mathf.Min(Time.unscaledDeltaTime, .05f));
            lessonPosition.x = Mathf.Clamp(lessonPosition.x, -58, 58);
            lessonPosition.y = Mathf.Clamp(lessonPosition.y, -25, 25);
        }

        Vector2 LessonOrigin(MobileBattleLayout layout) => new Vector2(
            layout.Safe.x + layout.Safe.width * .365f, layout.Safe.center.y + 16) + lessonPosition;

        void DrawLessonField(Rect field)
        {
            var layout = new MobileBattleLayout(field, new Rect(field.x,field.yMax,field.width,0), default);
            if (Event.current.type != EventType.Repaint) return;
            if (!mobileGate.Blocked)
            {
                int count = CollectTouches(Vector2.zero);
                UpdateTouchLesson(layout, touchSamples, count);
            }
            DeployFill(field, new Color32(32,51,66,255));
            for (float x = field.x + 24; x < field.xMax; x += 28)
                DeployFill(new Rect(x,field.y,1,field.height), new Color32(255,255,255,12));
            for (float y = field.y + 18; y < field.yMax; y += 28)
                DeployFill(new Rect(field.x,y,field.width,1), new Color32(255,255,255,12));
            bool fresh = Time.unscaledTime < lessonUntil && lessonFeedback != null;
            string feedback = lessonSlot >= 0 ? lessonTouch.Dragging ? "调整方向后松手释放，也可拖到取消区" :
                "点空地释放技能，或点取消" : fresh ? lessonFeedback :
                lessonTouch.Move.sqrMagnitude > .01f ? "移动中，松开摇杆停止" : "试一试    /    拖动摇杆或技能键";
            GUI.Label(new Rect(field.x+15,field.y+6,field.width-30,24), feedback, controlIndex);
            DrawTouchPad(layout, lessonTouch);
            for (int i=0; i<3; i++)
            {
                var button = layout.Skill(i);
                bool selected = i == lessonSlot;
                Glass(button, selected ? ControlAccent : DockInk,100);
                Glass(button, selected ? ControlAccent : DockEdge, 100, 1);
                BattleLabel(button, SkillKeys[i].ToString(), dockTime, selected ? ControlInk : Color.white);
            }
            if (lessonSlot >= 0)
            {
                DrawAimHandle(layout.Skill(lessonSlot),layout,lessonTouch);
                DrawTouchCancel(layout, lessonTouch);
            }
            var at = LessonOrigin(layout);
            var direction = lessonSlot >= 0 ? lessonTouch.CanCast(layout) ? lessonTouch.Delta : Vector2.zero :
                fresh ? lessonAim : Vector2.zero;
            if (direction.sqrMagnitude > .01f)
            {
                float length = Mathf.Clamp(direction.magnitude,18,42);
                var previous = GUI.matrix;
                // Rotate in logical GUI space, then apply the display scale.
                // RotateAroundPivot treats the pivot as a screen pixel here.
                var tilt = Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x) * Mathf.Rad2Deg);
                GUI.matrix = previous * Matrix4x4.TRS(at,tilt,Vector3.one);
                DeployFill(new Rect(0,-1,length,2),ControlAccent);
                Glass(new Rect(length-4,-4,8,8),ControlAccent,4);
                GUI.matrix = previous;
#if UNITY_STANDALONE_WIN
                lessonTipPixel = (at + direction.normalized * length) * InterfaceScale;
#endif
            }
            Glass(new Rect(at.x-17,at.y-17,34,34),DockMint,17,1);
            Glass(new Rect(at.x-8,at.y-8,16,16),DockMint,8);
        }

        void DrawTouchLesson(float width, float height)
        {
            PrepareBattleStyles();
            PrepareDock();
            var area = new Rect(0,0,width,height);
            var safe = MobileSafe(area);
            DeployFill(area, ControlPaper);
            if (deploymentCity != null) GUI.DrawTexture(area,deploymentCity,ScaleMode.ScaleAndCrop);
            DeployFill(area,new Color(.95f,.96f,.98f,.48f));
            float w = Mathf.Min(806,safe.width-44);
            float h = Mathf.Min(422,safe.height-24);
            float x = Mathf.Floor(safe.center.x-w/2), y = Mathf.Floor(safe.center.y-h/2);
            DeployFill(new Rect(x,y+2,20,10), ControlAccent);
            GUI.Label(new Rect(x+26,y-3,170,19),"TOUCH CONTROLS",controlMark);
            GUI.Label(new Rect(x,y+13,225,39),"触屏操作",controlTitle);

            bool Button(Rect rect, string label, bool primary = false)
            {
                bool pressed = GUI.Button(rect,GUIContent.none,GUIStyle.none);
                DeployFill(rect,primary ? ControlAccent : ControlInk);
                GUI.Label(new Rect(rect.x+14,rect.y,rect.width-22,rect.height),label,primary ? controlActive : controlButton);
                return pressed;
            }
            bool keyboard = Button(new Rect(x+w-197,y+10,110,38),"键鼠设置   ›");
            bool back = Button(new Rect(x+w-80,y+10,80,38),"返回");
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            { back = true; Event.current.Use(); }
            float bottom = y + h;
            var field = new Rect(x,y+60,w,Mathf.Max(154,h-224));
            DrawLessonField(field);
            float row = (bottom-field.yMax-58)/3;
            DeployFill(new Rect(x,field.yMax,w,row*3), Color.white);
            void Hint(int i,string action,string detail)
            {
                float top = field.yMax+i*row;
                if (i != 0) DeployFill(new Rect(x+14,top,w-28,1),ControlLine);
                GUI.Label(new Rect(x+14,top,92,row),action,controlActive);
                GUI.Label(new Rect(x+111,top,w-124,row),detail,controlHelp);
            }
            Hint(0,"移动与普攻","按住普攻连打，拖动选敌，松手锁定。拖回中心可解锁。");
            Hint(1,"瞄准施法","轻点智能选敌，拖动手动瞄准。松手释放，拖到取消区可取消。");
            Hint(2,"升级与购买","点技能图标上的 + 学习或升级。点源石锭打开商店，购物时对局继续。");
            GUI.Label(new Rect(x,bottom-44,w-205,36),"编成页的「操作设置」可再次打开此页。",controlHelp);
            bool done = Button(new Rect(x+w-192,bottom-46,192,46), NeedsControlSetup ? "进入编成                 →" : "返回编成                 →", true);
            if (back)
            {
                changingControls = false;
                ResetTouchLesson();
                if (NeedsControlSetup) ReturnToTerminal();
            }
            else if (keyboard) { ResetTouchLesson(); showKeyboardSettings = true; }
            else if (done) AcceptTouchLesson();
        }
    }
}
