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
            ClearRelease();
            controlScheme = scheme;
            PlayerPrefs.SetString(controlPrefsKey, scheme);
            PlayerPrefs.Save();
            changingControls = false;
            aiming = null;
            ResetTouchLesson();
        }

        GUIStyle controlTitle, controlSub, controlKeys, controlHelp, controlMark, controlIndex;
        GUIStyle controlDescription, controlButton, controlActive, controlLetter;

        void PrepareControls()
        {
            if (controlTitle != null) return;
            DeploymentStyles();
            controlTitle = TerminalText(26, Color.white, true);
            controlSub = TerminalText(21, Color.white, true);
            controlMark = TerminalText(10, Muted, true);
            controlIndex = TerminalText(11, Signal, true);
            controlDescription = TerminalText(12, Body);
            controlHelp = DeployStyle(12, Muted);
            controlKeys = TerminalText(13, Color.white, true, TextAnchor.MiddleRight);
            controlButton = TerminalText(13, Color.white, true);
            controlActive = TerminalText(13, Ink, true);
            controlLetter = TerminalText(14, Ink, true);
            controlLetter.alignment = TextAnchor.MiddleCenter;
        }

        void DrawControlSetup(float width, float height)
        {
            if (width <= 0 || height <= 0) return;
            PrepareControls();
            if (TouchInterface && !showKeyboardSettings) { DrawTouchLesson(width, height); return; }
            // Keep the two alternatives comparable. In a portrait window they
            // stack, and in a very small window the entire layout scales to fit.
            var screen = new Rect(0,0,width,height);
            var safe = MobileSafe(screen);
            CityBackdrop(screen);
            bool stacked = safe.width < 550 && safe.height > safe.width;
            float fit = Mathf.Min(1, safe.width / (stacked ? 330 : 600), safe.height / (stacked ? 654 : 405));
            if (fit <= 0) return;
            var prior = GUI.matrix;
            GUI.matrix = prior * Matrix4x4.TRS(new Vector3(safe.x,safe.y,0),Quaternion.identity,new Vector3(fit,fit,1));
            width = safe.width / fit;
            height = safe.height / fit;

            float gap = stacked ? 12 : 16;
            float w = Mathf.Clamp(width * .86f, stacked ? 298 : 564, stacked ? 424 : 830);
            float h = stacked ? Mathf.Clamp(height * .91f, 625, 750) : Mathf.Clamp(height * .86f, 374, 460);
            float x = Mathf.Round((width-w)*.5f), y = Mathf.Round((height-h)*.5f);
            DeployFill(new Rect(x,y+5,20,3),Signal);
            GUI.Label(new Rect(x+26,y-3,180,19),"CONTROL PRESETS",controlMark);
            GUI.Label(new Rect(x,y+15,w,39),"选择操作方式",controlTitle);

            var cancel = new Rect(x+w-90,y+14,90,32);
            bool back = DeployButton(cancel, TouchInterface ? "返回" : "Esc   返回");
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                back = true;
                e.Use();
            }
            if(!TouchInterface && !stacked)
            {
                void CastOption(float left,string title,bool quick)
                {
                    var r=new Rect(left,y+14,86,32);
                    if(DeployButton(r,title,selected:CastOnRelease==quick))ChooseCastMode(quick);
                }
                CastOption(x+w-288,"点击确认",false);
                CastOption(x+w-199,"松键施放",true);
            }

            float cardWidth = stacked ? w : (w-gap)*.5f;
            float cardHeight = stacked ? (h-104-gap)*.5f : h-108;
            var a = new Rect(x,y+65,cardWidth,cardHeight);
            var b = new Rect(stacked ? x : a.xMax+gap, stacked ? a.yMax+gap : a.y,cardWidth,cardHeight);
            bool ark = DrawSchemeCard(a,false);
            bool lol = DrawSchemeCard(b,true);
            float foot = b.yMax+10;
            Glass(new Rect(x,foot,w,32),Card,3);
            if (TouchInterface)
                GUI.Label(new Rect(x+12,foot,w-20,32),"选择键鼠方案不会改变触屏的摇杆和施法手势。",controlHelp);
            else
            {
                GUI.Label(new Rect(x+10,foot,66,32),"镜头  F2",controlHelp);
                void Mode(float left, bool free, string label)
                {
                    var r = new Rect(left,foot+3,76,26);
                    if (DeployButton(r,label,selected:FreeCamera==free)) SelectCameraMode(free);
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
            bool hover = GUI.enabled && !TouchInterface && r.Contains(Event.current.mousePosition);
            float inset = Mathf.Clamp(r.width*.06f, 14, 24);
            float header = Mathf.Clamp(r.height*.34f, 90, 114);
            float footer = Mathf.Clamp(r.height*.15f, 36, 46);
            float x = r.x+inset, w = r.width-inset*2;
            Glass(new Rect(r.x-1,r.y-1,r.width+2,r.height+2),chosen ? Signal : hover ? DockMint : Line,5,2);
            Glass(r,Card,4);
            Glass(new Rect(r.x,r.y,r.width,header),chosen ? HeaderBlue : Paper,4);
            DeployFill(new Rect(r.x+inset,r.y+header-1,w,1),Line);
            float center = r.y+header*.5f;
            GUI.Label(new Rect(x,center-36,150,18),lol ? "02    /    LOL" : "01    /    PRTS",controlIndex);
            GUI.Label(new Rect(x,center-18,150,32),lol ? "鼠标点地移动" : "键盘移动",controlSub);
            GUI.Label(new Rect(x,center+16,174,20),CastOnRelease?"按住瞄准，松键施放":"按技能键瞄准，左键施放",controlDescription);
            DrawControlDevice(r.xMax-inset-48,center,lol);

            float row = (r.height-header-footer-16)*.25f;
            float first = r.y+header+8;
            void Binding(int index,string label,string keys)
            {
                float y = first+row*index;
                if (index>0) DeployFill(new Rect(x,y,w,1),Line);
                GUI.Label(new Rect(x,y,w*.51f,row),label,controlHelp);
                GUI.Label(new Rect(x+w*.48f,y,w*.52f,row),keys,controlKeys);
            }
            Binding(0,"移动",lol ? "右键点地或按住" : "WASD / 右键");
            Binding(1,"技能",lol ? "Q   /   W   /   E" : "Q   /   E   /   R");
            Binding(2,"召唤师技能",lol ? "D   /   F" : "F   /   G");
            Binding(3,"普攻",lol ? "左右键 / A / V" : "左右键点敌 / V");
            var bar = new Rect(r.x,r.yMax-footer,r.width,footer);
            Glass(bar,chosen ? Signal : hover ? CoolSelection : Paper,3);
            var style = chosen ? controlActive : controlButton;
            GUI.Label(new Rect(x,bar.y,w-24,footer),chosen ? "当前方案" : lol ? "使用 LOL 方案" : "使用 PRTS 方案",style);
            if(chosen)GUI.Label(new Rect(r.xMax-inset-14,bar.y,18,footer),"✓",style);
            else TerminalArrow(new Vector2(r.xMax-inset-6,bar.center.y),DockMint,4);
            return click;
        }

        static void ControlShape(Rect r,Color color,float radius)
        {
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }

        void DrawControlDevice(float x,float y,bool mouse)
        {
            // Warm keycaps show the movement input for each scheme.
            if (mouse)
            {
                ControlShape(new Rect(x-22,y-34,44,69),new Color32(101,117,139,255),21);
                ControlShape(new Rect(x-22,y-36,44,67),Body,21);
                // Both buttons can move on open ground.
                GUI.BeginGroup(new Rect(x-22,y-36,44,30));
                ControlShape(new Rect(0,0,44,44),Signal,21);
                GUI.EndGroup();
                DeployFill(new Rect(x-1,y-36,2,31),Ink);
                DeployFill(new Rect(x-22,y-6,44,2),Ink);
                ControlShape(new Rect(x-4,y-25,8,14),Ink,4);
                return;
            }
            void Key(float dx,float dy,string letter)
            {
                var cap = new Rect(x+dx-14,y+dy-14,28,26);
                ControlShape(new Rect(cap.x,cap.y+3,28,26),Brass,3);
                ControlShape(cap,Signal,3);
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

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Keep the roster-only command on PC. Never aim at a hidden position.
        bool OpenNearlTargets123D()
        {
            if(TouchInterface || localMatch==null || room!=null || nativeRoom!=null ||
               connected || !string.IsNullOrEmpty(token) || playingReplay!=null)return false;
            var me=InputCaster();
            if(me?.hero!="nearl2" || SunCharge.Ready(me))return false;

            ResetCursorAttack();
            desktopSuggestion=null;
            string reason=null;
            if(!me.alive || me.stun>0)reason="当前无法施放逐夜烁光";
            else if(me.skillLv==null || me.skillLv.Length<=2 || me.skillLv[2]<=0)reason="逐夜烁光尚未学习";
            // A training level jump can unlock R before the 5s spawn fence expires.
            else if(localView.training176!=null && localView.time+3f<5f)
                reason="开局泉水保护，请稍后施放";
            else if(me.skill28?.cost?.Length>2 && me.mp<me.skill28.cost[2])reason="法力不足";
            else if(localView.roster==null || !System.Array.Exists(localView.roster,row=>RosterTarget52(me,row)))
                reason="当前没有存活的敌方干员";
            if(reason!=null)
            {
                DismissDesktopAim(Time.frameCount);
                ShowBattleTip(reason);
                return true;
            }
            BeginNearl258(me);
            return true;
        }
#endif
        // In click mode, a still cursor accepts the highlighted suggestion.
        // Release mode always takes the cursor direction.
        void BattleHotkey(string action, int index)
        {
            if(action=="skill" && index==2 && ThrowNorthAgain())return;
            if(InputCaster()?.Rider125==true)
            {
                aiming=null;cooldownTip="骑乘中 · 仅可移动，火山自动索敌";
                cooldownTipUntil=Time.unscaledTime+.72f;
                return;
            }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(action=="skill" && index==2 && ChoosingNearl258){CloseNearl258();return;}
#endif
            if(!Aim(action,index))return;
            if(action=="skill" && index==2 && InputCaster() is Unit caster && caster.hero=="saria")
            {
                BeginFist(caster,KeyCode.Mouse0,false);
                return;
            }
            if(action=="skill" && index==2 && StartNorthThrow())return;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(action=="skill" && index==2 && OpenNearlTargets123D())return;
#endif
            if(!TouchInterface && action=="skill" && DesktopPetSkill(index))return;
            if(!TouchInterface && !releaseRequested)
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
                if(me.hero!="eyja" || index!=2 || me.spring125?.phase!=2)
                    battlefield?.ShowSkillPulse(index,guide);
                aiming=null;
                Order(new BattleOrder{type=action,i=index,slot=index,x=me.x,z=me.z,
                    p=new Point{x=me.x,z=me.z}});
            }
            suppressLeftFrame=Time.frameCount;
        }

        bool GroundOnly(string action, int index)
        {
            if(action==HexCast)return true;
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
            waitingCast=null;
            CancelPointerDrag();
            aiming = null;
            ClearRelease();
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

        // Unit-targeted equipment resolves its own legal target from the ground point.
        bool DesktopSamplesGround()=>(aiming=="item160" && PcItems30) || GroundOnly(aiming,slot);
        bool RightClickGroundOnly => aiming != null || FistHeld;
        bool DesktopPointerGroundOnly()
        {
            var e = Event.current;
            return (e != null && e.type == EventType.MouseDown && e.button == 1) ? RightClickGroundOnly : DesktopSamplesGround();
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
            !store && !tactics && !score && !dockMenu && !attributesOpen && !MonitorOpen && !BlockBattleInput && !frontTransition && rulesTraining == null && playingReplay == null &&
            rawMap == null && !library && draftView == null;

        // Only a confirmed ground movement can capture a drag.
        // Crossing into another control ends it until the next physical press.
        enum PointerDrag { None, Move }
        PointerDrag pointerDrag;
        Vector2 dragPosition;
        float nextMoveOrder;
        // Let a drag change direction once per simulation step. Stationary
        // pointers still send nothing, including during a protected windup.
        float MoveInterval => nativeRoom!=null ? 1f/EmbeddedMatch.RoomHz : .05f;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        enum DragGate257E { None, Aim, Cast, Shot }
        DragGate257E dragGate257E;
        float dragOrderedAt257E;
        int dragSwing257E;

        bool HeldDrag257E => pointerDrag==PointerDrag.Move && !TouchInterface && BattlePointerReady &&
            Application.isFocused && Input.GetMouseButton(1) && InputCaster()?.alive==true;

        bool HoldAfterOrder257E(BattleOrder order)
        {
            bool shot=order.type=="attack" && order.action=="cursorAttack" && order.resumeMove;
            if((!shot && order.type!="skill" && order.type!="summon") || !HeldDrag257E)return false;
            dragGate257E=shot ? DragGate257E.Shot : DragGate257E.Cast;
            dragOrderedAt257E=localView.time;
            dragSwing257E=InputCaster()?.attack188?.id??0;
            nextMoveOrder=Time.unscaledTime+MoveInterval;
            return true;
        }

        // Defer automatic repeat orders only. A new physical right press still
        // takes the normal path and can deliberately cancel the windup.
        bool AwaitDrag257E(Rect area,Vector2 cursor,bool left,bool right,float now)
        {
            if(!right || !BattlePointerReady || !WorldInput(area,cursor) || BattleMini(area).Contains(cursor))
            { CancelPointerDrag();return true; }
            if(dragGate257E==DragGate257E.Aim)
            {
                if(aiming==null)CancelPointerDrag();
                return true;
            }
            if(left && dragGate257E==DragGate257E.Cast)return true;
            if(aiming!=null || left){CancelPointerDrag();return true;}
            var me=InputCaster();
            if(me?.alive!=true){CancelPointerDrag();return true;}
            if(now<nextMoveOrder || localView.time<=dragOrderedAt257E)return true;
            if(dragGate257E!=DragGate257E.Shot)return false;
            // One older VM step may still be in flight. Wait for this swing or
            // the existing retry interval on a rejected/out-of-range request.
            return me.attack188?.phase=="windup" ||
                ((me.attack188?.id??0)==dragSwing257E && localView.time-dragOrderedAt257E<.15f);
        }
#endif

        void CancelPointerDrag()
        {
            pointerDrag=PointerDrag.None;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            dragGate257E=DragGate257E.None;
#endif
        }

        void BeginMoveDrag(Point point)
        {
            pointerDrag = PointerDrag.Move;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            dragGate257E=DragGate257E.None;
#endif
            dragPosition = new Vector2(point.x, point.z);
            nextMoveOrder = Time.unscaledTime + MoveInterval;
        }

        void ContinuePointerDrag(Rect area, Vector2 cursor, bool left, bool right, float now, bool preview = false)
        {
            if (pointerDrag == PointerDrag.None) return;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            bool resume257E=!preview && dragGate257E!=DragGate257E.None;
            if(resume257E && AwaitDrag257E(area,cursor,left,right,now))return;
#else
            const bool resume257E=false;
#endif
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
            // A cast/attack may clear the route even when the pointer hasn't moved.
            if (!resume257E && (target - dragPosition).sqrMagnitude < .04f) return;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            dragGate257E=DragGate257E.None;
#endif
            dragPosition = target;
            SteerCursorAttack();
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
            if (!BattlePointerReady || !WorldInput(area,cursor)) { CancelPointerDrag(); return; }
            if (!ClaimDesktopPress(button, true, frame)) return;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(!(button==0 && HeldDrag257E && (dragGate257E==DragGate257E.Aim ||
                 dragGate257E==DragGate257E.Cast && suppressLeftFrame==frame)))
#endif
                CancelPointerDrag();
            bool groundOnly = button == 1 ? RightClickGroundOnly : DesktopSamplesGround();
            if (button==1) aiming=null;
            var mini = BattleMini(area);
            if (mini.Contains(cursor))
            {
                ApplyMinimapPress(button, battlefield.MinimapPoint(mini, cursor));
                return;
            }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(button==0 && PointPatient128(area,cursor,true))return;
#endif
            if(button==0 && ConfirmSuggestion(cursor))return;
            if(button==0 && TryWardPressP0(area,cursor,true))return;
            bool handled = battlefield.IssuePoint(area, cursor, options.team, aiming != null,
                (point, unit) => ApplyBattlePress(button, point, unit), true, groundOnly,
                button == 0 ? LocalId : null,aiming=="skill"?slot:-1);
            // The sampled cursor can already be off terrain. Let MouseDown try its own position.
            if (!handled && button == 1) polledPressFrame[button] = -1;
        }

        void DesktopBattleClick(Point point, Unit enemy)
        {
            int button = Event.current.button;
            if ((uint)button > 1 || !ClaimDesktopPress(button, false, Time.frameCount)) return;
            if(button==0 && ConfirmSuggestion(Event.current.mousePosition))return;
            if(button==0 && TryWardPressP0(DesktopBattleArea(out _),Event.current.mousePosition,true))return;
            #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(button==0 && PointPatient128(DesktopBattleArea(out _),Event.current.mousePosition,true))return;
#endif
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
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(DefeatedSeat257E(InputCaster()) && (button!=0 || aiming!="training176"))return;
#endif
            if(FistHeld)
            {
                if(button==1 && MouseScheme && point!=null)
                    Order(new BattleOrder{type="moveTo",x=point.x,z=point.z});
                return;
            }
            // Ground steering can change the route without discarding a buffered A.
            if (button == 1 && (enemy == null || aiming != null))
            {
                SteerCursorAttack();
                aiming=null;
                LocalPoint(point, null);
                BeginMoveDrag(point);
            }
            else
            {
                resumeBufferedMove = pendingCursorAttack = false;
                if (aiming != null || enemy != null) LocalPoint(point, enemy);
            }
        }
    }
}
