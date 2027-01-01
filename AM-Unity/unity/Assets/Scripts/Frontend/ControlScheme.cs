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
        string SavedControls => controlScheme ?? (controlScheme = PcPreferences64.GetString(controlPrefsKey, ""));
        bool MouseScheme => SavedControls == "lol";
        string SkillKeys => MouseScheme ? "QWE" : "QER";


        void ShowControls()
        {
            ResetTouchLesson();
            changingControls = true;
        }

        void SaveControls(string scheme)
        {
            ResetCursorAttack();
            CancelPointerDrag();
            EndKeyEdit();
            controlScheme = scheme;
            PcPreferences64.SetString(controlPrefsKey, scheme);
            PcPreferences64.Save();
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

        GUIStyle controlTitle, controlKeys, controlHelp, controlMark, controlIndex;
        GUIStyle controlButton, controlActive, controlLetter;
        GUIStyle presetTitle,presetCaption,presetDevice,presetIndex,presetNote;

        void PrepareControls()
        {
            if (controlTitle != null) return;
            controlTitle = DeployStyle(29, ControlInk, true);
            controlMark = DeployStyle(10, ControlInk, true);
            controlIndex = DeployStyle(11, ControlAccent, true);
            controlHelp = DeployStyle(12, new Color32(64,78,90,255));
            controlKeys = DeployStyle(13, ControlInk, true);
            controlKeys.alignment = TextAnchor.MiddleRight;
            controlButton = DeployStyle(13, Color.white, true);
            controlActive = DeployStyle(13, ControlInk, true);
            controlLetter = DeployStyle(14, ControlInk, true);
            controlLetter.alignment = TextAnchor.MiddleCenter;
            // Touch lessons use the original yellow marks and controlTitle.
            presetTitle=TerminalText(23,Color.white,true);
            presetCaption=TerminalText(9,PrtsCyan,true);
            presetDevice=TerminalText(20,Color.white,true);
            presetIndex=TerminalText(10,PrtsCyan,true);
            presetNote=TerminalText(11,PrtsPale);
        }

        void DrawControlSetup(float width, float height)
        {
            if (width <= 0 || height <= 0) return;
            if(settingsPage19A){DrawPcSettings(width,height);return;}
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
            DeployFill(screen, new Color32(9,14,18,177));

            float gap = stacked ? 12 : 16;
            float w = Mathf.Clamp(width * .86f, stacked ? 298 : 564, stacked ? 424 : 830);
            float h = stacked ? Mathf.Clamp(height * .91f, 625, 750) : Mathf.Clamp(height * .86f, 374, 460);
            float x = Mathf.Round((width-w)*.5f), y = Mathf.Round((height-h)*.5f);
            var shell=new Rect(x-10,y-5,w+20,h+12);
            DeployFill(shell,new Color32(230,234,236,255));
            DeployFill(new Rect(shell.x,shell.y,shell.width,62),PrtsBlack);
            float stripes=x+w-135;
            for(int i=0;i<15;i++)
                TerminalLine(new Vector2(stripes-i*5,y-4),new Vector2(stripes-i*5-28,y+56),
                    2,new Color(1,1,1,.11f));
            DeployFill(new Rect(shell.x,y+55,shell.width,2),PrtsCyan);
            GUI.Label(new Rect(x+5,y,185,16),"PRTS   /   CONTROL PRESETS",presetCaption);
            ControlKeyEvent(Event.current);
            GUI.Label(new Rect(x+4,y+13,w-104,36),"选择操作方式",presetTitle);
            if(PcSettingsSupported && !TouchInterface && !NeedsControlSetup && !stacked)
            {
                var help=new Rect(x+174,y+6,w-270,23);
                GUI.Label(help,bindingMessage??((FourthSkill.Has(options?.hero)?"1–4":"1–3")+" 技能    5 / 6 召唤师技能    7 回城"),presetNote);
                help.y+=21;
                GUI.Label(help,"按数字改键 · 退格重置当前组 · 装备 1–6（海克斯加 Ctrl）",presetNote);
            }

            var cancel = new Rect(x+w-90,y+14,90,32);
            bool back = GUI.Button(cancel, GUIContent.none, GUIStyle.none);
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                back = true;
                e.Use();
            }
            DeployFill(cancel, cancel.Contains(e.mousePosition) ? ControlBlue : PrtsGrey);
            PrtsFrame(cancel,new Color(1,1,1,.38f));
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
                    if (GUI.Button(r,GUIContent.none,GUIStyle.none)){SelectCameraMode(free);UiSound(UiCue.Toggle);}
                    bool chosen = FreeCamera == free;
                    DeployFill(r,chosen ? PrtsGrey : r.Contains(e.mousePosition) ? ControlLine : ControlPaper);
                    if(chosen)DeployFill(new Rect(r.x,r.yMax-2,r.width,2),PrtsCyan);
                    GUI.Label(new Rect(left+12,r.y,60,26),label,chosen ? controlButton : controlActive);
                }
                Mode(x+72,false,"跟随角色");
                Mode(x+151,true,"自由镜头");
                string help = stacked ? "F11 全屏" :
                    FreeCamera && FollowF128(options?.hero,MouseScheme) ? KeyWord(LayoutKeys(options.hero,false)[1])+(options.hero=="talulah"?" 开盾或反击，按住 F1 跟随角色":" 施放第二技能，按住 F1 跟随角色") : FreeCamera
                    ? "边缘平移或中键拖动，按住空格跟随，松开停留"
                    : "按住小地图左键拖动查看，松开回到角色";
                GUI.Label(new Rect(x+238,foot,w-242,32),help,controlHelp);
                if (!stacked && w>=620) GUI.Label(new Rect(x+w-70,foot,66,32),"F11 全屏",controlHelp);
            }
            GUI.matrix = prior;
            if (back)
            {
                EndKeyEdit();
                UiSound(UiCue.Back);
                if (TouchInterface) { ResetTouchLesson(); return; }
                changingControls = false;
                if (NeedsControlSetup) ReturnToTerminal();
            }
            else if (ark || lol){SaveControls(lol ? "lol" : "ark");UiSound(UiCue.Confirm);}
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
            DeployFill(new Rect(r.x+1,r.y+3,r.width,r.height),ControlShadow);
            if (emphasize) PrtsFrame(new Rect(r.x-2,r.y-2,r.width+4,r.height+4),chosen?PrtsCyan:Muted,2);
            DeployFill(r,Color.white);
            var band=new Rect(r.x,r.y,r.width,header);
            DeployFill(band,PrtsGrey);
            PrtsShade(band,chosen?new Color32(13,47,62,255):PrtsBlack,true);
            float center=r.y+header*.5f;
            GUI.Label(new Rect(x,center-36,145,18),lol?"02    /    LOL":"01    /    PRTS",presetIndex);
            GUI.Label(new Rect(x,center-18,145,32),lol?"鼠标点地移动":"键盘移动",presetDevice);
            GUI.Label(new Rect(x,center+16,144,20),"指向技能按键后左键确认",presetNote);
            DrawControlDevice(r.xMax-inset-(lol?29:46),center,lol);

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
            var id=options?.hero;
            var keys=LayoutKeys(id,lol);
            Binding(1,"技能",SkillLine(id,lol));
            Binding(2,"召唤师 / 回城",KeyWord(keys[4])+"  "+KeyWord(keys[5])+"   /   "+KeyWord(keys[6])+(lol?"":" · Y"));
            Binding(3,"普攻",lol ? "左键 / A / V" : "左键点敌 / V");
            var bar = new Rect(r.x,r.yMax-footer,r.width,footer);
            DeployFill(bar,chosen?PrtsCyan:hover?ControlBlue:PrtsGrey);
            if(chosen)
            {
                DeployFill(new Rect(bar.xMax-39,bar.y,39,bar.height),new Color(1,1,1,.21f));
                TerminalLine(new Vector2(bar.xMax-50,bar.yMax-1),new Vector2(bar.xMax-30,bar.y+1),2,
                    new Color(1,1,1,.44f));
            }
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

        // A smoke run with explicit window dimensions must not become the user's first-start default.
        const string DisplayPreference="ash.desktop.manualWindow.v1";
        static bool HasDisplayOverride()
        {
            foreach(var arg in System.Environment.GetCommandLineArgs())
                if(arg.StartsWith("-screen-",System.StringComparison.OrdinalIgnoreCase)
                    || arg.Equals("-parentHWND",System.StringComparison.OrdinalIgnoreCase)
                    || arg.Equals("-popupwindow",System.StringComparison.OrdinalIgnoreCase)
                    || arg.Equals("-window-mode",System.StringComparison.OrdinalIgnoreCase))return true;
            return false;
        }
        static void ApplyDesktopResolution()
        {
            if(Application.isBatchMode || HasDisplayOverride())return;
            if(PcPreferences64.GetInt(DisplayPreference,0)==1)
            {
                // This product has no Unity window history on its first run. Keep local sizes untouched.
                if(PcPreferences64.Imported(DisplayPreference) && Screen.fullScreen)
                    Screen.SetResolution(960,640,FullScreenMode.Windowed);
                return;
            }
            var desktop=Screen.currentResolution;
            if(desktop.width<=0 || desktop.height<=0)return;
            if(!Screen.fullScreen || Screen.width!=desktop.width || Screen.height!=desktop.height)
                Screen.SetResolution(desktop.width,desktop.height,FullScreenMode.FullScreenWindow);
        }

        void ToggleFullscreen()
        {
            if(!HasDisplayOverride())PcPreferences64.SetInt(DisplayPreference,Screen.fullScreen?1:0);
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
                DirectionAxis(1, KeyCode.D, KeyCode.RightArrow, KeyCode.A, KeyCode.LeftArrow),
                DirectionAxis(16, KeyCode.W, KeyCode.UpArrow, KeyCode.S, KeyCode.DownArrow));
        }

        // After refocus block only stale held keys. A fresh down edge is always usable.
        bool DirectionHeld(KeyCode key, int bit)
        {
            bool held=Input.GetKey(key);
            if((pcHeldArrows & bit)==0)return held;
            if(held && !Input.GetKeyDown(key))return false;
            pcHeldArrows &= ~bit;
            return held;
        }

        int DirectionAxis(int mask, KeyCode positive, KeyCode positiveAlt, KeyCode negative, KeyCode negativeAlt)
        {
            bool plus = DirectionHeld(positive,mask) | DirectionHeld(positiveAlt,mask<<1);
            bool minus = DirectionHeld(negative,mask<<2) | DirectionHeld(negativeAlt,mask<<3);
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
            if(!PcBattle53 || playingReplay!=null || localView==null)return false;
            var me=InputCaster();
            if(me?.hero!="nearl2" || SunCharge2513.Ready(me))return false;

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
                UtilityTip53(reason);
                return true;
            }
            BeginNearl258(me);
            return true;
        }
#endif

        // Desktop keys and skill tiles share the same two-stage targeting.
        // The initial mouse position only anchors the suggested preview.
        void BattleHotkey(string action, int index)
        {
            if(action=="skill" && index==2 && ThrowNorthAgain())return;
            if(action=="skill" && (uint)index<2 && CompanionSkillKey26(index))return;
            #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(InputCaster()?.Rider125==true)
            {
                aiming=null;cooldownTip="骑乘中 · 仅可移动，火山自动索敌";
                cooldownTipUntil=Time.unscaledTime+.72f;
                return;
            }
#endif
            #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(action=="skill" && index==2 && ChoosingNearl258){CloseNearl258();return;}
#endif
            if(!Aim(action,index))return;
            if(!TouchInterface)UiSound(UiCue.Battle);
            if(action=="skill" && index==2 && StartNorthThrow())return;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(action=="skill" && index==2 && OpenNearlTargets123D())return;
#endif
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
                #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if(me.hero!="eyja" || index!=2 || me.spring125?.phase!=2)
#endif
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
            CancelPointerDrag();
            aiming = null;
            cancelledDesktopFrame = frame;
        }

        bool CancelDesktopInput(bool escape)
        {
            if (!escape) return false;
            if(aiming!=null)UiSound(UiCue.Back);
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
            if (pcBlurred || ControlsOpen || settingsPage19A || SuppressDesktopPress(button, frame)) return false;
            var other = polled ? guiPressFrame : polledPressFrame;
            if (other[button] == frame)
            {
                other[button] = -1;
                return false;
            }
            (polled ? polledPressFrame : guiPressFrame)[button] = frame;
            return true;
        }

        // Unit items perform their own team-aware target search on PC. Preserve
        // the raw cursor for that search without changing the item's aim class.
        bool DesktopSamplesGround() => (aiming=="item160" && PcItems30) || GroundOnly(aiming, slot);

        bool DesktopPointerGroundOnly()
        {
            var e = Event.current;
            return (e != null && e.type == EventType.MouseDown && e.button == 1) || DesktopSamplesGround();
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

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        enum DragGate257E { None, Aim, Cast, Shot }
        DragGate257E dragGate257E;
        float dragOrderedAt257E;
        int dragSwing257E;

        bool HeldDrag257E => pointerDrag==PointerDrag.Move && !TouchInterface && BattlePointerReady &&
            !pcBlurred && Application.isFocused && Input.GetMouseButton(1) && InputCaster()?.alive==true;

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
            if (preview) rulesTraining.MoveTo(PreviewSeat, target.x, target.y);
            else Order(new BattleOrder { type = "moveTo", x = target.x, z = target.y });
        }

        void ReadDesktopBattlePointer()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (!Application.isFocused) { companion26=default;CancelPointerDrag(); return; }
            if(companion26.active)UpdateCompanionInput26();
            bool left = Input.GetMouseButtonDown(0), right = Input.GetMouseButtonDown(1);
            if (!left && !right && pointerDrag == PointerDrag.None) return;
            var area = DesktopBattleArea(out var cursor);
            if (left || right) PollDesktopButtons(left, right, area, cursor, Time.frameCount);
            else ContinuePointerDrag(area, cursor, Input.GetMouseButton(0), Input.GetMouseButton(1), Time.unscaledTime);
#endif
        }

        void PollDesktopButtons(bool left, bool right, Rect area, Vector2 cursor, int frame)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            bool confirming257E=!right && left && HeldDrag257E &&
                (dragGate257E==DragGate257E.Aim || dragGate257E==DragGate257E.Cast && suppressLeftFrame==frame);
            if(!confirming257E)
#endif
                CancelPointerDrag();
            // Right wins simultaneous presses. Consume the matching IMGUI
            // left event as well so cancellation cannot turn into an attack.
            if (right)
            {
                if (left) suppressLeftFrame=frame;
                if (aiming!=null && !WorldInput(area,cursor)){UiSound(UiCue.Back);DismissDesktopAim(frame);}
                else DispatchBattlePress(1,area,cursor,frame);
            }
            else if (left) DispatchBattlePress(0,area,cursor,frame);
        }

        void DispatchBattlePress(int button, Rect area, Vector2 cursor, int frame)
        {
            if (!BattlePointerReady || !WorldInput(area,cursor) || !ClaimDesktopPress(button, true, frame)) return;
            bool cancelledAim26=button==1 && aiming!=null;
            if(cancelledAim26){UiSound(UiCue.Back);aiming=null;}
            var mini = BattleMini(area);
            if (mini.Contains(cursor))
            {
                ApplyMinimapPress(button, battlefield.MinimapPoint(mini, cursor));
                return;
            }
            if(button==0 && ConfirmSuggestion(cursor))return;
            if(button==0 && TryWardPressP0(area,cursor,true))return;
            if(!cancelledAim26 && CompanionPress26(button,area,cursor))return;
            battlefield.IssuePoint(area, cursor, options.team, aiming != null,
                (point, unit) => ApplyBattlePress(button, point, unit), true, button == 1 || DesktopSamplesGround(),
                LocalId,aiming=="skill"?slot:-1);
        }

        void DesktopBattleClick(Point point, Unit enemy)
        {
            int button = Event.current.button;
            if ((uint)button > 1 || !ClaimDesktopPress(button, false, Time.frameCount)) return;
            if(button==0 && ConfirmSuggestion(Event.current.mousePosition))return;
            if(button==0 && TryWardPressP0(DesktopBattleArea(out _),Event.current.mousePosition,true))return;
            if(CompanionPress26(button,DesktopBattleArea(out _),Event.current.mousePosition))return;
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
                if (!Input.GetKey(BattleFollowKey)) LookAtMinimap(point);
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
