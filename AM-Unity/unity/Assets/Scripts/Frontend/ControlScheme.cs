using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        string controlPrefsKey = "ash.controlScheme.v1";
        string controlScheme;
        bool changingControls;
        bool NeedsControlSetup => string.IsNullOrEmpty(SavedControls);
        bool ControlsOpen => changingControls;
        string SavedControls => controlScheme ?? (controlScheme = PlayerPrefs.GetString(controlPrefsKey, ""));
        bool MouseScheme => SavedControls == "lol";
        string SkillKeys => MouseScheme ? "QWE" : "QER";
        string SummonKeys => MouseScheme ? "DF" : "FG";

        void ShowControls()
        {
            ResetTouchLesson();
            changingControls = true;
        }

        void SaveControls(string scheme)
        {
            ResetCursorAttack();
            CancelPointerDrag();
            controlScheme = scheme;
            PlayerPrefs.SetString(controlPrefsKey, scheme);
            PlayerPrefs.Save();
            changingControls = false;
            aiming = null;
            ResetTouchLesson();
        }

        static readonly Color ControlInk = new Color32(25,33,43,255);
        static readonly Color ControlPaper = new Color32(242,244,245,255);
        static readonly Color ControlAccent = new Color32(255,218,54,255);
        static readonly Color ControlBlue = new Color32(35,81,231,255);
        static readonly Color ControlLine = new Color32(217,223,228,255);
        static readonly Color ControlShadow = new Color32(18,32,47,42);

        GUIStyle controlTitle, controlSub, controlKeys, controlHelp, controlMark, controlIndex;
        GUIStyle controlDescription, controlButton, controlActive, controlLetter;

        void PrepareControls()
        {
            if (controlTitle != null) return;
            controlTitle = DeployStyle(29, ControlInk, true);
            controlSub = DeployStyle(22, Color.white, true);
            controlMark = DeployStyle(10, ControlInk, true);
            controlIndex = DeployStyle(11, ControlAccent, true);
            controlDescription = DeployStyle(12, new Color32(224,231,239,255));
            controlHelp = DeployStyle(12, new Color32(64,78,90,255));
            controlKeys = DeployStyle(13, ControlInk, true);
            controlKeys.alignment = TextAnchor.MiddleRight;
            controlButton = DeployStyle(13, Color.white, true);
            controlActive = DeployStyle(13, ControlInk, true);
            controlLetter = DeployStyle(14, ControlInk, true);
            controlLetter.alignment = TextAnchor.MiddleCenter;
        }

        void DrawControlSetup(float width, float height)
        {
            if (width <= 0 || height <= 0) return;
            PrepareControls();
            if (TouchInterface && !showKeyboardSettings) { DrawTouchLesson(width, height); return; }
            // Keep the two alternatives comparable. In a portrait window they
            // stack, and in a very small window the entire layout scales to fit.
            bool stacked = width < 550 && height > width;
            float fit = Mathf.Min(1, Mathf.Min(width / (stacked ? 330 : 600), height / (stacked ? 654 : 405)));
            var prior = GUI.matrix;
            GUI.matrix = prior * Matrix4x4.Scale(new Vector3(fit,fit,1));
            width /= fit;
            height /= fit;
            var screen = new Rect(0,0,width,height);
            DeployFill(screen, ControlPaper);
            if (deploymentCity != null) GUI.DrawTexture(screen, deploymentCity, ScaleMode.ScaleAndCrop);
            DeployFill(screen, new Color(.95f,.96f,.98f,.41f));

            float gap = stacked ? 12 : 16;
            float w = Mathf.Clamp(width * .86f, stacked ? 298 : 564, stacked ? 424 : 830);
            float h = stacked ? Mathf.Clamp(height * .91f, 625, 750) : Mathf.Clamp(height * .86f, 374, 460);
            float x = Mathf.Round((width-w)*.5f), y = Mathf.Round((height-h)*.5f);
            DeployFill(new Rect(x,y+2,20,10),ControlAccent);
            GUI.Label(new Rect(x+26,y-3,180,19),"CONTROL PRESETS",controlMark);
            GUI.Label(new Rect(x,y+15,w,39),"选择操作方式",controlTitle);

            var cancel = new Rect(x+w-90,y+14,90,32);
            bool back = GUI.Button(cancel, GUIContent.none, GUIStyle.none);
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                back = true;
                e.Use();
            }
            DeployFill(cancel, cancel.Contains(e.mousePosition) ? ControlBlue : ControlInk);
            GUI.Label(new Rect(cancel.x+13,cancel.y,70,32),TouchInterface ? "返回" : "Esc   返回",controlButton);

            float cardWidth = stacked ? w : (w-gap)*.5f;
            float cardHeight = stacked ? (h-104-gap)*.5f : h-108;
            var a = new Rect(x,y+65,cardWidth,cardHeight);
            var b = new Rect(stacked ? x : a.xMax+gap, stacked ? a.yMax+gap : a.y,cardWidth,cardHeight);
            bool ark = DrawSchemeCard(a,false);
            bool lol = DrawSchemeCard(b,true);
            float foot = b.yMax+10;
            DeployFill(new Rect(x,foot,w,32),new Color(1,1,1,.94f));
            if (TouchInterface)
                GUI.Label(new Rect(x+12,foot,w-20,32),"选择键鼠方案不会改变触屏的摇杆和施法手势。",controlHelp);
            else
            {
                GUI.Label(new Rect(x+10,foot,66,32),"镜头  F2",controlHelp);
                void Mode(float left, bool free, string label)
                {
                    var r = new Rect(left,foot+3,76,26);
                    if (GUI.Button(r,GUIContent.none,GUIStyle.none)) SelectCameraMode(free);
                    bool chosen = FreeCamera == free;
                    DeployFill(r,chosen ? ControlBlue : r.Contains(e.mousePosition) ? ControlLine : ControlPaper);
                    GUI.Label(new Rect(left+12,r.y,60,26),label,chosen ? controlButton : controlActive);
                }
                Mode(x+72,false,"跟随角色");
                Mode(x+151,true,"自由镜头");
                string help = stacked ? "F11 全屏" : FreeCamera
                    ? "边缘平移或中键拖动，按住空格跟随，松开停留"
                    : "按住小地图左键拖动查看，松开回到角色";
                GUI.Label(new Rect(x+238,foot,w-242,32),help,controlHelp);
                if (!stacked && w>=620) GUI.Label(new Rect(x+w-70,foot,66,32),"F11 全屏",controlHelp);
            }
            GUI.matrix = prior;
            if (back)
            {
                if (TouchInterface) { ResetTouchLesson(); return; }
                changingControls = false;
                if (NeedsControlSetup) ReturnToTerminal();
            }
            else if (ark || lol) SaveControls(lol ? "lol" : "ark");
        }

        bool DrawSchemeCard(Rect r, bool lol)
        {
            bool click = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (Event.current.type != EventType.Repaint) return click;
            bool chosen = SavedControls == (lol ? "lol" : "ark");
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            bool emphasize = hover || chosen;
            float inset = Mathf.Clamp(r.width*.06f, 14, 24);
            float header = Mathf.Clamp(r.height*.34f, 90, 114);
            float footer = Mathf.Clamp(r.height*.15f, 36, 46);
            float x = r.x+inset, w = r.width-inset*2;
            DeployFill(new Rect(r.x+2,r.y+4,r.width,r.height),ControlShadow);
            if (emphasize)
                DeployFill(new Rect(r.x-2,r.y-2,r.width+4,r.height+4),chosen ? ControlAccent : ControlBlue);
            DeployFill(r,Color.white);
            DeployFill(new Rect(r.x,r.y,r.width,header),ControlInk);
            float center = r.y+header*.5f;
            GUI.Label(new Rect(x,center-36,150,18),lol ? "02    /    LOL" : "01    /    PRTS",controlIndex);
            GUI.Label(new Rect(x,center-18,150,32),lol ? "鼠标点地移动" : "键盘移动",controlSub);
            GUI.Label(new Rect(x,center+16,174,20),"指向技能按键后左键确认",controlDescription);
            DrawControlDevice(r.xMax-inset-48,center,lol);

            float row = (r.height-header-footer-16)*.25f;
            float first = r.y+header+8;
            void Binding(int index,string label,string keys)
            {
                float y = first+row*index;
                if (index>0) DeployFill(new Rect(x,y,w,1),ControlLine);
                GUI.Label(new Rect(x,y,w*.51f,row),label,controlHelp);
                GUI.Label(new Rect(x+w*.48f,y,w*.52f,row),keys,controlKeys);
            }
            Binding(0,"移动",lol ? "右键点地或按住" : "WASD / 右键");
            Binding(1,"技能",lol ? "Q   /   W   /   E" : "Q   /   E   /   R");
            Binding(2,"召唤师技能",lol ? "D   /   F" : "F   /   G");
            Binding(3,"普攻",lol ? "左键 / A / V" : "左键点敌 / V");
            var bar = new Rect(r.x,r.yMax-footer,r.width,footer);
            DeployFill(bar,chosen ? ControlAccent : hover ? ControlBlue : ControlInk);
            var style = chosen ? controlActive : controlButton;
            GUI.Label(new Rect(x,bar.y,w-24,footer),chosen ? "当前方案" : lol ? "使用 LOL 方案" : "使用 PRTS 方案",style);
            GUI.Label(new Rect(r.xMax-inset-14,bar.y,18,footer),chosen ? "✓" : "→",style);
            return click;
        }

        static void ControlShape(Rect r,Color color,float radius)
        {
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }

        void DrawControlDevice(float x,float y,bool mouse)
        {
            // The yellow keys show the movement input for each scheme.
            if (mouse)
            {
                ControlShape(new Rect(x-22,y-34,44,69),new Color32(101,117,139,255),21);
                ControlShape(new Rect(x-22,y-36,44,67),ControlPaper,21);
                // Both buttons can move on open ground.
                GUI.BeginGroup(new Rect(x-22,y-36,44,30));
                ControlShape(new Rect(0,0,44,44),ControlAccent,21);
                GUI.EndGroup();
                DeployFill(new Rect(x-1,y-36,2,31),ControlInk);
                DeployFill(new Rect(x-22,y-6,44,2),ControlInk);
                ControlShape(new Rect(x-4,y-25,8,14),ControlInk,4);
                return;
            }
            void Key(float dx,float dy,string letter)
            {
                var cap = new Rect(x+dx-14,y+dy-14,28,26);
                ControlShape(new Rect(cap.x,cap.y+3,28,26),new Color32(177,132,16,255),3);
                ControlShape(cap,ControlAccent,3);
                GUI.Label(cap,letter,controlLetter);
            }
            Key(0,-17,"W");
            Key(-32,16,"A");
            Key(0,16,"S");
            Key(32,16,"D");
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        int windowWidth=960, windowHeight=640;

        void ToggleFullscreen()
        {
            if(Screen.fullScreen)
            {
                Screen.SetResolution(windowWidth,windowHeight,FullScreenMode.Windowed);
                return;
            }
            windowWidth=Screen.width;
            windowHeight=Screen.height;
            var desktop=Screen.currentResolution;
            Screen.SetResolution(desktop.width,desktop.height,FullScreenMode.FullScreenWindow);
        }
#endif

        Vector2 KeyboardDirection()
        {
            if (MouseScheme) return Vector2.zero;
            return new Vector2(
                DirectionAxis(KeyCode.D, KeyCode.RightArrow, KeyCode.A, KeyCode.LeftArrow),
                DirectionAxis(KeyCode.W, KeyCode.UpArrow, KeyCode.S, KeyCode.DownArrow));
        }

        static int DirectionAxis(KeyCode positive, KeyCode positiveAlt, KeyCode negative, KeyCode negativeAlt)
        {
            bool plus = Input.GetKey(positive) || Input.GetKey(positiveAlt);
            bool minus = Input.GetKey(negative) || Input.GetKey(negativeAlt);
            // Some short taps arrive as a down edge with neither key held at the time of polling.
            if (!plus && !minus)
            {
                plus = Input.GetKeyDown(positive) || Input.GetKeyDown(positiveAlt);
                minus = Input.GetKeyDown(negative) || Input.GetKeyDown(negativeAlt);
            }
            return (plus ? 1 : 0) - (minus ? 1 : 0);
        }

        static float InterfaceScale => Mathf.Clamp(Mathf.Min(Screen.width/800f,Screen.height/480f),.5f,2.5f);

        static Rect DesktopBattleArea(out Vector2 cursor)
        {
            float scale=InterfaceScale;
            cursor=new Vector2(Input.mousePosition.x/scale,(Screen.height-Input.mousePosition.y)/scale);
            return new Rect(0,0,Screen.width/scale,Screen.height/scale);
        }

        // Desktop keys and skill tiles share the same two-stage targeting.
        // The initial mouse position only anchors the suggested preview.
        void BattleHotkey(string action, int index)
        {
            if(!Aim(action,index))return;
            if(!TouchInterface)
            {
                DesktopBattleArea(out var cursor);
                BeginDesktopSuggestion(cursor);
            }
            ResetCursorAttack();
            if(action=="summon")
            {
                if(options.summons==null || (uint)index>=options.summons.Length)return;
                string spell=options.summons[index];
                if(!SelfSummoner(spell))return;
                battlefield?.ShowSkillPulse(index,null,spell);
                aiming=null;
                Order(new BattleOrder{type=action,i=index,slot=index});
            }
            else
            {
                var guide=CurrentAim(index);
                var shape=guide?.shape;
                if(shape!="self" && shape!="selfCircle" && shape!="buff")return;
                // Self casts do not depend on the current cursor or a picked unit.
                var me=System.Array.Find(localView.units,u=>u.id==LocalId);
                battlefield?.ShowSkillPulse(index,guide);
                aiming=null;
                Order(new BattleOrder{type=action,i=index,slot=index,x=me.x,z=me.z,
                    p=new Point{x=me.x,z=me.z}});
            }
            suppressLeftFrame=Time.frameCount;
        }

        bool GroundOnly(string action, int index)
        {
            if(action=="skill")return SkillUsesGround(index);
            if(action=="item160")return ShopGroundTarget(index);
            return action=="summon" && options.summons!=null &&
                (uint)index<options.summons.Length && options.summons[index]=="flash";
        }

        int suppressLeftFrame = -1, cancelledDesktopFrame = -1;
        readonly int[] polledPressFrame = { -1, -1 };
        readonly int[] guiPressFrame = { -1, -1 };

        void DismissDesktopAim(int frame)
        {
            CancelPointerDrag();
            aiming = null;
            cancelledDesktopFrame = frame;
        }

        bool CancelDesktopInput(bool escape)
        {
            if (!escape) return false;
            DismissDesktopAim(Time.frameCount);
            return true;
        }

        // An instant cast must not also start a basic attack on the same
        // target. Keep independent right-click movement and next-frame clicks.
        bool SuppressDesktopPress(int button, int frame) =>
            frame == cancelledDesktopFrame || (button == 0 && frame == suppressLeftFrame);

        // Unity exposes each physical press through both Update and IMGUI.
        // Pair across sources only. Two IMGUI clicks in one rendered frame are still two clicks.
        bool ClaimDesktopPress(int button, bool polled, int frame)
        {
            if (SuppressDesktopPress(button, frame)) return false;
            var other = polled ? guiPressFrame : polledPressFrame;
            if (other[button] == frame)
            {
                other[button] = -1;
                return false;
            }
            (polled ? polledPressFrame : guiPressFrame)[button] = frame;
            return true;
        }

        bool DesktopPointerGroundOnly()
        {
            var e = Event.current;
            return (e != null && e.type == EventType.MouseDown && e.button == 1) || GroundOnly(aiming, slot);
        }

        void ConsumePolledBattlePress(Rect area)
        {
            var e = Event.current;
            if (e.type != EventType.MouseDown || (uint)e.button > 1 || !WorldInput(area,e.mousePosition)) return;
            if (polledPressFrame[e.button] != Time.frameCount && !SuppressDesktopPress(e.button, Time.frameCount)) return;
            polledPressFrame[e.button] = -1;
            e.Use();
        }

        bool BattlePointerReady => battlefield != null && localView != null && string.IsNullOrEmpty(localView.winner) &&
            !store && !tactics && !score && !frontTransition && rulesTraining == null && playingReplay == null &&
            rawMap == null && !library && draftView == null;

        // Only a confirmed ground movement can capture a drag.
        // Crossing into another control ends it until the next physical press.
        enum PointerDrag { None, Move }
        PointerDrag pointerDrag;
        Vector2 dragPosition;
        float nextMoveOrder;
        // Network matches tick at 20 Hz. Give a held pointer one opportunity
        // to update per tick while preserving the existing solo repeat rate.
        float MoveInterval => nativeRoom!=null || room!=null ? .05f : .1f;

        void CancelPointerDrag() => pointerDrag = PointerDrag.None;

        void BeginMoveDrag(Point point)
        {
            pointerDrag = PointerDrag.Move;
            dragPosition = new Vector2(point.x, point.z);
            nextMoveOrder = Time.unscaledTime + MoveInterval;
        }

        void ContinuePointerDrag(Rect area, Vector2 cursor, bool left, bool right, float now, bool preview = false)
        {
            if (pointerDrag == PointerDrag.None) return;
            if (preview ? previewAim || !area.Contains(cursor) : !BattlePointerReady || aiming != null || !WorldInput(area, cursor))
            {
                CancelPointerDrag();
                return;
            }
            var mini = preview ? DuelMini(area) : BattleMini(area);
            if (!right || left || mini.Contains(cursor)) { CancelPointerDrag(); return; }
            if (now < nextMoveOrder) return;
            nextMoveOrder = now + MoveInterval;
            if (!battlefield.TryGroundPoint(area, cursor, out var ground)) return;
            var target = new Vector2(ground.x, ground.z);
            if ((target - dragPosition).sqrMagnitude < .04f) return;
            dragPosition = target;
            if (preview) rulesTraining.MoveTo(PreviewSeat, target.x, target.y);
            else Order(new BattleOrder { type = "moveTo", x = target.x, z = target.y });
        }

        void ReadDesktopBattlePointer()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (!Application.isFocused) { CancelPointerDrag(); return; }
            bool left = Input.GetMouseButtonDown(0), right = Input.GetMouseButtonDown(1);
            if (!left && !right && pointerDrag == PointerDrag.None) return;
            var area = DesktopBattleArea(out var cursor);
            if (left || right) PollDesktopButtons(left, right, area, cursor, Time.frameCount);
            else ContinuePointerDrag(area, cursor, Input.GetMouseButton(0), Input.GetMouseButton(1), Time.unscaledTime);
#endif
        }

        void PollDesktopButtons(bool left, bool right, Rect area, Vector2 cursor, int frame)
        {
            CancelPointerDrag();
            // Right wins simultaneous presses. Consume the matching IMGUI
            // left event as well so cancellation cannot turn into an attack.
            if (right)
            {
                if (left) suppressLeftFrame=frame;
                if (aiming!=null && !WorldInput(area,cursor)) DismissDesktopAim(frame);
                else DispatchBattlePress(1,area,cursor,frame);
            }
            else if (left) DispatchBattlePress(0,area,cursor,frame);
        }

        void DispatchBattlePress(int button, Rect area, Vector2 cursor, int frame)
        {
            if (!BattlePointerReady || !WorldInput(area,cursor) || !ClaimDesktopPress(button, true, frame)) return;
            if (button==1) aiming=null;
            var mini = BattleMini(area);
            if (mini.Contains(cursor))
            {
                ApplyMinimapPress(button, battlefield.MinimapPoint(mini, cursor));
                return;
            }
            if(button==0 && ConfirmSuggestion(cursor))return;
            battlefield.IssuePoint(area, cursor, options.team, aiming != null,
                (point, unit) => ApplyBattlePress(button, point, unit), true, button == 1 || GroundOnly(aiming, slot),
                LocalId,aiming=="skill"?slot:-1);
        }

        void DesktopBattleClick(Point point, Unit enemy)
        {
            int button = Event.current.button;
            if ((uint)button > 1 || !ClaimDesktopPress(button, false, Time.frameCount)) return;
            if(button==0 && ConfirmSuggestion(Event.current.mousePosition))return;
            ApplyBattlePress(button, point, enemy);
        }

        void DesktopMinimapClick(Point point)
        {
            int button = Event.current.button;
            if ((uint)button > 1 || !ClaimDesktopPress(button, false, Time.frameCount)) return;
            ApplyMinimapPress(button, point);
        }

        void ApplyMinimapPress(int button, Point point)
        {
            if (button == 0 && aiming == null)
            {
                if (!Input.GetKey(KeyCode.Space)) LookAtMinimap(point);
                return;
            }
            ApplyBattlePress(button, point, null);
            CancelPointerDrag();
        }

        void ApplyBattlePress(int button, Point point, Unit enemy)
        {
            // Ground steering can change the route without discarding a buffered A.
            if (button != 1) pendingCursorAttack = false;
            if (button == 1)
            {
                aiming=null;
                LocalPoint(point, null);
                BeginMoveDrag(point);
            }
            else if (aiming != null || enemy != null) LocalPoint(point, enemy);
        }
    }
}
