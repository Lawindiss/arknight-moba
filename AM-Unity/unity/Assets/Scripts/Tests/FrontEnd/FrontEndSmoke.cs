#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal string SmokeHighlightedId=>skillPrimary?.id;
        internal bool SmokeVisibleToken(string id,string key)
        {
            if(string.IsNullOrEmpty(id) || !companions.TryGetValue(id,out var token))return false;
            return !actors.ContainsKey(id) && token.art==key && token.root.activeInHierarchy &&
                token.image && token.image.enabled && token.image.sprite &&
                token.image.sprite.texture==Resources.Load<Texture2D>(key);
        }

        internal bool SmokeReady(string key)=>sheets.TryGetValue(key,out var sheet) && sheet!=null &&
            (sheet.prefab!=null || sheet.frames!=null && sheet.frames[sheet.rows[1]*sheet.columns]!=null);
        internal Rect SmokePlate(string id)=>hudPlates.Find(p=>p.actor.unit.id==id).bounds;
        internal bool SmokeAttackPose(string id)=>actors.TryGetValue(id,out var actor) &&
            actor.pose.row==2 && actor.sheet!=null && actor.lastDrawnRow==actor.sheet.rows[2] && actor.image.sprite;
        internal bool SmokeWalkPose(string id)=>actors.TryGetValue(id,out var actor) &&
            actor.pose.row==1 && actor.sheet!=null && actor.lastDrawnRow==actor.sheet.rows[1] && actor.image.sprite;

        internal bool SmokeScoreClear()
        {
            if(ScoreBounds.width<=0 || !occupiedHud.Contains(ScoreBounds))return false;
            foreach(var rect in occupiedHud)
                if(rect!=ScoreBounds && rect.Overlaps(ScoreBounds))return false;
            return true;
        }

        internal Vector2 SmokeTorso(Rect area,string id)=>ActorPoint(area,actors[id],.52f);

        internal bool SmokeDefences(Rect screen,Snapshot snapshot,string team,string self)
        {
            if(defences==null || defences.childCount!=24)return false;
            int live=0;
            foreach(Transform model in defences)
            {
                if(!actors.TryGetValue(model.name,out var actor) || actor.root!=model.gameObject ||
                   actor.standing==null || actor.ruin==null || actor.towerHeight<4 ||
                   !actor.standing.activeInHierarchy || actor.ruin.activeInHierarchy)return false;
                live++;
            }
            var tower=actors["towerA5"];
            var point=ActorPoint(screen,tower,.62f);
            if(PickTarget(screen,point,"E",false,true)?.id!=tower.unit.id)return false;
            HoverEnemy(screen,point,"E");
            if(HoveredEnemy!=tower.unit.id || highlightedStructure==null)return false;
            ClearHover();
            Unit u=tower.unit;
            float hp=u.hp;
            u.alive=false;u.hp=0;
            Sync(snapshot,team,self);
            bool fallen=tower.ruin.activeInHierarchy && !tower.standing.activeSelf &&
                PickTarget(screen,point,"E",false,true)?.id!=u.id;
            u.alive=true;u.hp=hp;
            Sync(snapshot,team,self);
            if(!fallen || tower.ruin.activeSelf || !tower.standing.activeInHierarchy)return false;
            Debug.Log("FORTRESS_PLAY_PASS sites="+live+" pick, hover, collapse, restore");
            return true;
        }

        internal bool SmokeCampPick(Rect area,string id,string team,out Vector2 center)
        {
            center=Vector2.zero;
            foreach(var plate in hudPlates)
            {
                if(plate.actor.unit.id!=id || plate.bounds.width<=0)continue;
                center=plate.bounds.center;
                return PickTarget(area,center,team,false,true)?.id==id &&
                    PickTarget(area,ActorPoint(area,plate.actor,0),team,false,true)?.id==id;
            }
            return false;
        }
    }

    public sealed partial class LanClient
    {
        // Exercise the normal startup and menu entry points without changing saved controls.
        Vector2? smokeBuffPointer,smokeHoverPoint,smokeSkillPointer;
        bool smokeHeroesOnly;
        void CheckFrontEndSmokeArgs()
        {
            var args = Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(args, "-frontEndSmoke");
            if (flag >= 0 && flag + 1 < args.Length) StartCoroutine(VerifyFrontEnd(args[flag + 1]));
        }

        IEnumerator VerifyFrontEnd(string folder)
        {
            Directory.CreateDirectory(folder);
            autoEquipPrefsKey = "ash.smoke.frontEnd.autoEquip";
            PlayerPrefs.DeleteKey(autoEquipPrefsKey);
            controlPrefsKey = "ash.smoke.frontEnd.controls";
            cameraPrefsKey = "ash.smoke.frontEnd.camera";
            PlayerPrefs.DeleteKey(cameraPrefsKey);
            cameraPreference=-1;
            terminalKey="ash.smoke.terminalAlias";
            PlayerPrefs.DeleteKey(terminalKey);
            terminalInitialized=false;
            RestoreTerminal();
            PlayerPrefs.DeleteKey(controlPrefsKey);
            float deadline = Time.realtimeSinceStartup + 60;
            while (titlePortrait == null && !frontReady && Time.realtimeSinceStartup < deadline) yield return null;
            if(titlePortrait==null){FailSmoke("title operator unavailable");yield break;}
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder, "01-loading");
            while (!frontReady && loadFailure == null && Time.realtimeSinceStartup < deadline) yield return null;
            if (!frontReady || !NeedsControlSetup) { FailSmoke("front-end startup: " + loadFailure); yield break; }
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder, "01-login");
            if(terminalEntered){FailSmoke("login skipped");yield break;}
            terminalDraft="Dr. Ash";
            terminalRemember=true;
            EnterTerminal();
            terminalInitialized=false;
            RestoreTerminal();
            if(!terminalEntered || TerminalAlias!="Dr. Ash"){FailSmoke("local alias not remembered");yield break;}
            yield return null;
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder, "02-hall");
            if(hallPage!=HallPage.Home || ControlsOpen || NeedsControlSetup){FailSmoke("first entry did not reach hall");yield break;}
            ShowControls();
            yield return null;
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder, "02-controls");
#if !UNITY_EDITOR
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-displaySmoke") >= 0)
            {
                bool startFull = Screen.fullScreen;
                int w = Screen.width, h = Screen.height;
                for (int i = 0; i < 2; ++i)
                {
                    ToggleFullscreen();
                    yield return new WaitForSecondsRealtime(.7f);
                    if (Screen.fullScreen != (i == 0 ? !startFull : startFull))
                    { FailSmoke("fullscreen switch"); yield break; }
                    Debug.Log($"DISPLAY_SWITCH mode={Screen.fullScreenMode} size={Screen.width}x{Screen.height}");
                }
                if (Screen.width != w || Screen.height != h) { FailSmoke("display size restore"); yield break; }
                Debug.Log("DISPLAY_SWITCH_PASS");
            }
#endif
            touchLayoutSmoke = true;
            yield return null;
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder, "02-touch");
            if (!CheckLessonGesture()) { FailSmoke("touch lesson input"); yield break; }
            LessonMessage("已释放技能 Q",new Vector2(41,-30));
            yield return null;
            yield return new WaitForEndOfFrame();
            bool tip = false;
            SaveFrontFrame(folder, "02-touch-release", frame => {
                var color = frame.GetPixel(Mathf.FloorToInt(lessonTipPixel.x),frame.height-1-Mathf.FloorToInt(lessonTipPixel.y));
                tip = color.r > .9f && color.g > .7f && color.b < .38f;
            });
            if (!tip) { FailSmoke("touch indicator separated from aim"); yield break; }
            AcceptTouchLesson();
            touchLayoutSmoke = false;
            controlScheme = null;
            if (NeedsControlSetup || SavedControls != "ark") { FailSmoke("control scheme persistence"); yield break; }
            yield return null;
            yield return new WaitForEndOfFrame();
            Navigate(HallPage.Operators);
            yield return null;
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder, "03-roster");
            if (initialSelection || localMatch != null || frontCatalog.heroes.Length != 45)
            { FailSmoke("expected native roster before engine startup"); yield break; }
            ShowControls();
            yield return null;
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder,"04-settings");
            yield return null;
            if (!ControlsOpen) { FailSmoke("settings did not reopen"); yield break; }
            SaveControls("lol");
            ShowControls();
            AcceptTouchLesson();
            controlScheme = null;
            if (SavedControls != "lol" || ControlsOpen) { FailSmoke("touch lesson lost key choice"); yield break; }
            SaveControls("ark");
            Debug.Log("TOUCH_LESSON_PASS move, aim, release, cancel and saved preferences");
            Navigate(HallPage.Rules);
            yield return null;
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder,"05-options");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-scrim")>=0)
            {
                Scrim.Pick(options,6);
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"05-scrim");
                Debug.Log("SCRIM_MENU_PASS");
                Application.Quit(0);
                yield break;
            }
            Navigate(HallPage.Squad);
            SetConnectionTab(2);
            yield return null;
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder,"06-online");
            ReturnToTerminal();
            if(terminalEntered || webSetup || hallPage!=HallPage.Home){FailSmoke("title return");yield break;}
            terminalRemember=false;
            EnterTerminal();
            if(PlayerPrefs.HasKey(terminalKey)){FailSmoke("quick entry not cleared");yield break;}
            LaunchRulesPreview();
            while (frontTransition) yield return null;
            if (rulesTraining == null || localMatch != null) { FailSmoke("training launch: " + notice); yield break; }
            PreviewOrder("dummyAdd");
            yield return null;
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder, "07-selection");
            PreviewOrder("cursorAttack");
            deadline = Time.realtimeSinceStartup + 5;
            while (trainingState.DamageDealt == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            if (trainingState.DamageDealt <= 0) { FailSmoke("missing training hit"); yield break; }
            CloseLocal();
            yield return new WaitForEndOfFrame();
            if (!frontReady || NeedsControlSetup) { FailSmoke("failed return to roster"); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-riverSmoke") >= 0)
            {
                // Freeze the normal player loop while comparing the same hero on the lane and in cover.
                soakActive = soakDrain = true;
                options.map = "sanctuary-forest-185";
                options.team = "A";
                var launchArgs=Environment.GetCommandLineArgs();
                bool probeAttack=Array.IndexOf(launchArgs,"-basicAttackSmoke")>=0;
                bool rangedProbe=Array.IndexOf(launchArgs,"-rangedAttack")>=0;
                bool walkProbe=Array.IndexOf(launchArgs,"-walkAttackSmoke")>=0;
                options.hero = rangedProbe && (probeAttack || walkProbe)?"exusiai":probeAttack?"chen":"ulpian";
                options.training = true;
                options.record = false;
                localMatch = new EmbeddedMatch();
                PrepareLocalField(localMatch.Begin(options));
                controlScheme = "lol";
                CommitLocalView(localMatch.Step(0));
                ApplyLiveFrame(localMatch.Step(1));
                var spawn=Array.Find(localView.units,u=>u.id=="local");
                if(spawn?.autoShop?.inside!=true || !(spawn.items?.Length>0) || spawn.gold>=650)
                {FailSmoke("default auto buy at spawn");yield break;}
                Debug.Log("SPAWN_SHOP_PASS gold="+spawn.gold);
                localMatch.Step(129); // Wait out the spawn area constraint before positioning.
                var bed = activeMap.brushes[0];
                var call = typeof(EmbeddedMatch).GetMethod("Call", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                void Place(float x,float z)
                {
                    var point = JsonUtility.ToJson(new Point{x=x,z=z});
                    call.Invoke(localMatch,new object[] { null,
                        "(()=>{const p=battle.players.find(u=>u.id==='local'),at="+point+";p.x=at.x;p.z=at.z;p.cd=.4;return 'ok'})()" });
                }
                Place(0,0);
                ApplyLiveFrame(localMatch.Step(0));
                ConfigureBattleCamera();
                var screen=DesktopBattleArea(out _);
                if(probeAttack)
                {
                    // Walk, press A and immediately reverse. Exercise the real
                    // input, VM, event projection and rendered release frames.
                    Unit Player()=>Array.Find(localView.units,u=>u.id==LocalId);
                    Order(new BattleOrder{type="training176",action="dummyAdd",x=rangedProbe?13:6,z=1});
                    ApplyLiveFrame(localMatch.Step(10));
                    ApplyBattlePress(1,new Point{x=8,z=0},null);
                    ApplyLiveFrame(localMatch.Step(1));
                    var target=Array.Find(localView.units,u=>u.trainingDummy176);
                    if(target==null || Player().x<=0){FailSmoke("walking attack setup");yield break;}
                    yield return new WaitForSecondsRealtime(.8f);
                    var at=Player().x;
                    AttackNearestInRange(screen,battlefield.SmokeTorso(screen,target.id));
                    ApplyBattlePress(1,new Point{x=-7,z=0},null);
                    int probeSwing=0;
                    bool launched=false,flight=false,hit=false,turned=false;
                    for(int tick=0;tick<18;tick++)
                    {
                        ApplyLiveFrame(localMatch.Step(1));
                        var me=Player();
                        var motion=me.attack188;
                        if(motion==null || motion.target!=target.id || probeSwing!=0 && motion.id!=probeSwing ||
                            motion.phase=="cancelled" || !launched && Mathf.Abs(me.x-at)>.01f)
                        {FailSmoke("lost or interrupted walking A at "+tick);yield break;}
                        probeSwing=motion.id;
                        bool release=!launched && motion.phase=="recovery";
                        if(release)
                        {
                            int ms=Mathf.RoundToInt((motion.launchAt-motion.startedAt)*1000);
                            if(ms!=100 || ms!=(tick+1)*50)
                            {FailSmoke("wrong release for "+options.hero+" at "+ms+" ms, tick "+tick);yield break;}
                            if(!battlefield.SmokeAttackPose(me.id))
                            {FailSmoke("missing planted release "+options.hero);yield break;}
                            Debug.Log("WINDUP_PASS "+options.hero+" ms="+ms);
                        }
                        if(launched && localView.time<motion.launchAt+.149f)
                        {
                            if(Mathf.Abs(me.x-at)>.01f || !battlefield.SmokeAttackPose(me.id))
                            {FailSmoke("lost planted follow-through "+options.hero);yield break;}
                        }
                        else if(launched && !turned)
                        {
                            if(me.x>=at-.01f){FailSmoke("late turn after release");yield break;}
                            if(!battlefield.SmokeWalkPose(me.id))
                            {FailSmoke("first turn kept attack pose "+options.hero);yield break;}
                            turned=true;
                        }
                        launched|=release;
                        bool airborne=Array.Exists(localView.flyingProjectiles195??Array.Empty<WorldEffect>(),
                            shot=>shot.owner==me.id && shot.slot<0 && shot.kind=="homing");
                        bool travelling=airborne && !release;
                        bool contact=Array.Exists(localView.events??Array.Empty<CombatEvent>(),e=>e.type=="hit" && e.to==target.id && e.from==me.id && e.n>0);
                        string stage=contact && !hit?"contact":release?"launch":travelling && !flight?"flight":
                            tick==0?"windup":hit && turned?"recovery":null;
                        flight|=travelling;
                        hit|=contact;
                        if(stage==null)continue;
                        yield return new WaitForEndOfFrame();
                        SaveFrontFrame(folder,options.hero+"-"+stage);
                        if(stage=="recovery")break;
                        // Exclude PNG encoding time from the next pose sample.
                        yield return null;
                    }
                    if(!launched || !turned || !hit || flight!=rangedProbe)
                    {FailSmoke("walking A launch, turn, flight or damage");yield break;}
                    Debug.Log("BASIC_ATTACK_PASS "+options.hero+" swing="+probeSwing+" flight="+flight);
                    Application.Quit(0);
                    yield break;
                }
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-sundialSmoke")>=0)
                {
                    if(!activeMap.Tideworks || activeMap.halfX!=165.6f){FailSmoke("live district");yield break;}
                    float maxError=0;
                    Vector2? anchor=null;
                    Physics.SyncTransforms();
                    foreach(var spot in new[]{("bridge",-6f,-6f),("reeds",-31f,31f),("mid",-34f,-34f),("gate",-92f,-92f),("inner",-65f,-65f),
                        ("citadel",-123f,-123f),("west",-139f,-139f),("east",122f,122f),
                        ("apse",137f,136f),("choir",-146f,-134f),("belfry",116f,135f),("sentry",-40f,-31f),("redgate",85f,86f),("bank",29f,-30f),("flank",-99f,99f),
                        ("weir",90f,-93f),("ferry",-100f,91f),("orchard",-73f,136f),("mill",84f,-96f),
                        ("pass",71f,-136f),("quay",-124f,68f),("forest",80f,-46f),("cross",-85f,9f),
                        ("sw",-148f,-148f),("ne",148f,148f),("nw",-145f,145f),("se",145f,-145f)})
                    {
                        Place(spot.Item2,spot.Item3);
                        var snapshot=localMatch.Step(0);
                        snapshot.vision=null;
                        ApplyLiveFrame(snapshot);
                        ConfigureBattleCamera();
                        for(int i=0;i<12;i++)yield return null;
                        var feet=battlefield.GroundScreen(screen,spot.Item2,spot.Item3);
                        if(!anchor.HasValue)anchor=feet;
                        if(Vector2.Distance(feet,anchor.Value)>.5f || feet.x>=screen.center.x)
                        {FailSmoke("edge follow "+spot.Item1+" "+feet+" vs "+anchor.Value);yield break;}
                        if(Mathf.Abs(spot.Item2)>140)
                        {
                            var sea=new Vector2(spot.Item2<0?screen.x+4:screen.xMax-4,screen.center.y);
                            if(battlefield.TryGroundPoint(screen,sea,out _)){FailSmoke("horizon click");yield break;}
                        }
                        foreach(var offset in new[]{Vector2.zero,new Vector2(7,-4),new Vector2(-9,8)})
                        {
                            var xy=new Vector2(spot.Item2,spot.Item3)+offset;
                            var pixel=battlefield.GroundScreen(screen,xy.x,xy.y);
                            if(!battlefield.TryGroundPoint(screen,pixel,out var world)){FailSmoke("ground pick "+spot.Item1);yield break;}
                            maxError=Mathf.Max(maxError,Vector2.Distance(xy,new Vector2(world.x,world.z)));
                        }
                        yield return new WaitForEndOfFrame();
                        SaveFrontFrame(folder,"sundial-"+spot.Item1);
                        if(spot.Item1=="sentry" && !battlefield.SmokeDefences(screen,snapshot,options.team,LocalId)){
                            FailSmoke("cathedral structures");yield break;
                        }
                    }
                    if(maxError>.03f){FailSmoke("terrain error "+maxError);yield break;}
                    Debug.Log("SUNDIAL_VIEW_PASS pick error="+maxError+" feet="+anchor);
                    Application.Quit(0);
                    yield break;
                }
                if(walkProbe)
                {
                    touchLayoutSmoke=true;
                    var pad=TouchLayout(screen);
                    Order(new BattleOrder{type="training176",action="dummyAdd",x=4,z=1});
                    ApplyLiveFrame(localMatch.Step(10));
                    Unit Walker()=>Array.Find(localView.units,u=>u.id=="local");
                    var axis=Vector2.right*40;
                    void StepTouch(TouchPhase left,TouchPhase right)
                    {
                        var fingers=new[]{new BattleTouch(1,left,pad.Pad.center+axis),
                            new BattleTouch(8,right,pad.Attack.center)};
                        ApplyMobileTouches(screen,pad,fingers,fingers.Length);
                        var dir=mobileTouches.Move;
                        if(movement.Read(dir,localView.time,true,false))
                            Order(new BattleOrder{type="move",x=dir.x,z=dir.y});
                        ApplyLiveFrame(localMatch.Step(1));
                        if(movement.AfterTick())Order(new BattleOrder{type="move"});
                    }
                    StepTouch(TouchPhase.Began,TouchPhase.Began);
                    attackReadyAt=0;
                    int countShots=0,lastSwing=-1;
                    float stopped=0;
                    bool watching=false,lifted=false,released=false;
                    for(int tick=0;tick<120;tick++)
                    {
                        var walk=Walker();
                        var swingNow=walk.attack188;
                        bool winding=swingNow?.phase=="windup";
                        bool turn=false;
                        // Turn and lift while the firing pose is still visible.
                        bool firstFrame=(winding || swingNow?.phase=="recovery") && swingNow.id!=lastSwing;
                        if(firstFrame)
                        {
                            if(watching){FailSmoke("no movement after launch");yield break;}
                            int ms=Mathf.RoundToInt((swingNow.launchAt-swingNow.startedAt)*1000);
                            if(ms!=100 || !winding)
                            {FailSmoke("touch windup "+ms+" phase="+swingNow.phase);yield break;}
                            stopped=walk.x;lastSwing=swingNow.id;countShots++;watching=true;
                            if(countShots==2){axis=-axis;turn=true;}
                            if(countShots==3)lifted=true;
                        }
                        if(watching && !released)
                        {
                            if(swingNow?.id!=lastSwing || Mathf.Abs(walk.x-stopped)>.02f ||
                                (!winding && swingNow.phase!="recovery"))
                            {FailSmoke("touch moved before release or lost the attack");yield break;}
                            released=!winding;
                            if(released && !battlefield.SmokeAttackPose(walk.id))
                            {FailSmoke("missing stick release pose "+options.hero);yield break;}
                        }
                        else if(watching && localView.time<swingNow.launchAt+.149f)
                        {
                            if(Mathf.Abs(walk.x-stopped)>.02f || !battlefield.SmokeAttackPose(walk.id))
                            {FailSmoke("stick cut off follow-through "+options.hero);yield break;}
                        }
                        else if(watching)
                        {
                            // First free tick respects the latest turn or lift.
                            float delta=walk.x-stopped;
                            if(walk.basicAttackCd199<=.01f ||
                                (lifted ? Mathf.Abs(delta)>.02f : delta*Mathf.Sign(axis.x)<=.05f))
                            {FailSmoke("wrong first touch step after release "+countShots);yield break;}
                            if(lifted ? !battlefield.SmokeAttackPose(walk.id) : !battlefield.SmokeWalkPose(walk.id))
                            {FailSmoke("stick release and first step out of sync "+options.hero);yield break;}
                            Debug.Log("WALK_ATTACK swing="+countShots+" from="+stopped+" to="+walk.x+
                                " followThroughMs="+Mathf.RoundToInt((localView.time-swingNow.launchAt)*1000));
                            watching=released=false;
                            if(lifted)
                            {
                                ApplyLiveFrame(localMatch.Step(5));
                                if(Mathf.Abs(Walker().x-stopped)>.02f){FailSmoke("drift after lift");yield break;}
                                break;
                            }
                            yield return new WaitForEndOfFrame();
                            SaveFrontFrame(folder,"mobile-walk-"+countShots);
                            if(!battlefield.SmokeScoreClear()){FailSmoke("score hid combat feedback");yield break;}
                        }
                        // Keep the same thumb down and patrol inside melee range.
                        if(!watching && !winding && (axis.x>0?walk.x>=5.5f:walk.x<=2))
                        {axis=-axis;turn=true;}
                        StepTouch(lifted?TouchPhase.Ended:turn?TouchPhase.Moved:TouchPhase.Stationary,TouchPhase.Stationary);
                        if(!lifted && mobileTouches.Move.x*axis.x<=0){FailSmoke("stick reset");yield break;}
                    }
                    if(countShots!=3 || watching){FailSmoke("walk attack swings "+countShots);yield break;}
                    Debug.Log("WALK_ATTACK_PASS "+options.hero+" held attack, forward, reverse, lift without drift");
                    Application.Quit(0);
                    yield break;
                }
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-mobileHudSmoke")>=0)
                {
                    var player=Array.Find(localView.units,u=>u.id=="local");
                    player.points=2;
                    player.skillLv=new[]{2,2,1};
                    player.level=7;
                    touchLayoutSmoke=true;
                    var layout=TouchLayout(screen);
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    for(int warm=0;warm<12;warm++)yield return null;
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"mobile-battle");
                    void PanelTap(Rect button)
                    {
                        TouchPanelTap(layout,new[]{new BattleTouch(7,TouchPhase.Began,button.center)},1);
                        TouchPanelTap(layout,new[]{new BattleTouch(7,TouchPhase.Ended,button.center)},1);
                    }
                    PanelTap(layout.Expand);
                    if(!score || localView.roster?.Length!=10){FailSmoke("mobile scoreboard");yield break;}
                    for(int warm=0;warm<20;warm++)yield return null;
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"mobile-score");
                    Debug.Log("MOBILE_SCORE_ROWS "+localView.roster.Length);
                    PanelTap(layout.Expand);
                    PanelTap(layout.Menu);
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"mobile-menu");
                    PanelTap(layout.Menu);
                    PanelTap(layout.Shop);
                    if(!store){FailSmoke("mobile shop");yield break;}
                    for(int warm=0;warm<32;warm++)yield return null;
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"mobile-shop");
                    SwitchPanel(BattlePanel.None);
                    void Finger(params BattleTouch[] samples)=>ApplyMobileTouches(screen,TouchLayout(screen),samples,samples.Length);
                    var stick=new BattleTouch(1,TouchPhase.Began,layout.Pad.center+new Vector2(33,-24));
                    var drag=new BattleTouch(2,TouchPhase.Began,layout.Skill(0).center);
                    var walkingStick=new BattleTouch(1,TouchPhase.Stationary,stick.point);
                    var panEnd=screen.center-new Vector2(170,-68);
                    Finger(stick,new BattleTouch(9,TouchPhase.Began,screen.center));
                    Finger(new BattleTouch(9,TouchPhase.Moved,panEnd),walkingStick);
                    if(battlefield.CameraLocked || !mobileTouches.Steering){FailSmoke("mobile pan");yield break;}
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"mobile-pan");
                    Finger(walkingStick,new BattleTouch(9,TouchPhase.Ended,panEnd));
                    if(!battlefield.CameraLocked || !mobileTouches.Steering){FailSmoke("pan release");yield break;}
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"mobile-return");
                    Finger();
                    Finger(stick,drag);
                    Finger(new BattleTouch(1,TouchPhase.Stationary,stick.point),
                        new BattleTouch(2,TouchPhase.Moved,drag.point+new Vector2(44,-21)));
                    if(battlefield.MobileAimPointer(screen,LocalId,CurrentAim(0),mobileTouches.Delta,out var aimPixel))smokeSkillPointer=aimPixel;
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"mobile-aim");
                    Finger(new BattleTouch(2,TouchPhase.Canceled,drag.point));
                    smokeSkillPointer=null;
                    options.summons=new[]{"flash","ignite"};
                    var flash=layout.Summon(0).center;
                    Finger(stick,new BattleTouch(9,TouchPhase.Began,flash));
                    Finger(new BattleTouch(9,TouchPhase.Moved,flash+new Vector2(33,-18)),
                        new BattleTouch(1,TouchPhase.Stationary,stick.point));
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"mobile-flash");
                    if(battlefield.IndicatorHint?.Contains("位移")!=true){FailSmoke("flash drag preview");yield break;}
                    Finger(new BattleTouch(9,TouchPhase.Moved,layout.Cancel.center));
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"mobile-cancel");
                    Finger(new BattleTouch(9,TouchPhase.Ended,layout.Cancel.center));
                    if(aiming!=null){FailSmoke("flash cancel");yield break;}
                    Finger(new BattleTouch(3,TouchPhase.Began,layout.Zoom.center));
                    var big=TouchLayout(screen);
                    Finger(new BattleTouch(4,TouchPhase.Began,big.Mini.center+new Vector2(32,-40)));
                    Finger();
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"mobile-map");
                    Finger(new BattleTouch(5,TouchPhase.Began,big.Follow.center));
                    Finger(new BattleTouch(6,TouchPhase.Began,big.Zoom.center));
                    Finger();
                    if(!battlefield.CameraLocked || largeMini || aiming!=null){FailSmoke("map gesture");yield break;}
                    bool Ready()
                    {
                        foreach(var seat in localView.roster)
                            if(!string.IsNullOrEmpty(seat.hero) && !battlefield.SmokeReady(seat.hero))return false;
                        foreach(var path in CommonArt())if(!battlefield.SmokeReady(path))return false;
                        return true;
                    }
                    float warmDeadline=Time.realtimeSinceStartup+8;
                    while(!Ready() && Time.realtimeSinceStartup<warmDeadline)yield return null;
                    if(!Ready())
                    {
                        foreach(var seat in localView.roster)
                            if(!string.IsNullOrEmpty(seat.hero) && !battlefield.SmokeReady(seat.hero))Debug.Log("COLD "+seat.hero);
                        foreach(var path in CommonArt())if(!battlefield.SmokeReady(path))Debug.Log("COLD "+path);
                        FailSmoke("art warmup");yield break;
                    }
                    Debug.Log("FIELD_WARMUP_PASS roster, waves and camps");
                    var oldUnits=localView.units;
                    float oldRange=player.range;
                    player.range=13;
                    var lockHero=new Unit{id="lock-hero",team="E",kind="hero",hero="chen",name="陈",
                        level=6,hp=760,maxHp=900,alive=true,x=10,z=6};
                    var soldier=new Unit{id="lock-minion",team="E",kind="minion",role="melee",
                        hp=180,maxHp=300,alive=true,x=5,z=-3};
                    Array.Resize(ref localView.units,oldUnits.Length+2);
                    localView.units[oldUnits.Length]=lockHero;
                    localView.units[oldUnits.Length+1]=soldier;
                    localView.time+=.2f;
                    battlefield.Sync(localView,options.team,LocalId);
                    for(int warm=0;warm<15;warm++)yield return null;
                    // The same two units must remain readable through both
                    // a multi-target operator footprint and a single-target lock.
                    Finger(drag);
                    Finger(new BattleTouch(2,TouchPhase.Moved,drag.point+new Vector2(44,-21)));
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"mobile-hit-area");
                    if(battlefield.IndicatorHint?.Contains("范围内 1")!=true)
                    {FailSmoke("skill footprint "+battlefield.IndicatorHint);yield break;}
                    Finger(new BattleTouch(2,TouchPhase.Canceled,drag.point));
                    var igniteButton=layout.Summon(1).center;
                    Finger(new BattleTouch(7,TouchPhase.Began,igniteButton));
                    Finger(new BattleTouch(7,TouchPhase.Moved,igniteButton+new Vector2(32,-16)));
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"mobile-ignite");
                    if(battlefield.IndicatorHint?.Contains("已锁定干员")!=true)
                    {FailSmoke("ignite highlight "+battlefield.IndicatorHint);yield break;}
                    Finger(new BattleTouch(7,TouchPhase.Canceled,igniteButton));
                    var attackPoint=layout.Attack.center;
                    Finger(stick,new BattleTouch(8,TouchPhase.Began,attackPoint));
                    var pull=attackPoint+new Vector2(41,-20);
                    Finger(new BattleTouch(8,TouchPhase.Moved,pull),new BattleTouch(1,TouchPhase.Stationary,stick.point));
                    if(touchFocus!=lockHero.id){FailSmoke("attack drag target "+touchFocus);yield break;}
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"mobile-lock");
                    var beforeLock=battlefield.SmokePlate(lockHero.id);
                    var ownPlate=battlefield.SmokePlate(LocalId);
                    player.basicAttackCd199=.5f;
                    attackReadyAt=0;
                    var steering=new BattleTouch(1,TouchPhase.Stationary,stick.point);
                    Finger(new BattleTouch(8,TouchPhase.Stationary,pull),steering);
                    if(attackLock!=lockHero.id || ShowAttackGuide){FailSmoke("attack line after lock");yield break;}
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"mobile-held-lock");
                    Finger(new BattleTouch(8,TouchPhase.Ended,pull),steering);
                    Finger(steering);
                    if(mobileTouches.Move==Vector2.zero){FailSmoke("lost stick on attack release");yield break;}
                    if(attackLock!=lockHero.id){FailSmoke("lost attack lock");yield break;}
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"mobile-locked");
                    selected=null;
                    ResetTouchAttack();
                    yield return new WaitForEndOfFrame();
                    if(beforeLock.width<=0 || beforeLock!=battlefield.SmokePlate(lockHero.id) ||
                        ownPlate!=battlefield.SmokePlate(LocalId)){FailSmoke("unstable health plate");yield break;}
                    Debug.Log("MOBILE_PLATE_PASS stable on lock and unlock");
                    Finger(new BattleTouch(1,TouchPhase.Ended,stick.point));
                    // Exercise the entire row. The rightmost enemy's plate
                    // would otherwise sit under the leftmost portrait.
                    Unit Opponent(string key,float x,float z)=>new Unit{id="portrait-"+key,team="E",kind="hero",
                        hero=key,level=6,hp=760,maxHp=900,alive=true,x=player.x+x,z=player.z+z};
                    localView.units=new[]{player,Opponent("saria",8,-6),Opponent("ulpian",-8,-7),
                        Opponent("schwarz",-9,4),Opponent("eyja",3,11),Opponent("chen",14,5)};
                    localView.time+=.2f;
                    battlefield.Sync(localView,options.team,LocalId);
                    for(int warm=0;warm<20;warm++)yield return null;
                    for(int i=0;i<Battlefield.PortraitTargets.Capacity;i++)
                    {
                        var at=layout.Portrait(i).center;
                        Finger(new BattleTouch(9,TouchPhase.Began,at));
                        Finger(new BattleTouch(9,TouchPhase.Ended,at));
                        if(battlefield.PortraitLock!=localView.units[i+1].id || mobileTouches.Panning ||
                            mobileTouches.Attacking || mobileTouches.CapturingSkill)
                        {FailSmoke("portrait tap "+i);yield break;}
                    }
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"mobile-portraits");
                    foreach(var u in localView.units)
                    {
                        var plate=battlefield.SmokePlate(u.id);
                        for(int i=0;i<Battlefield.PortraitTargets.Capacity;i++)
                            if(plate.width<=0 || plate.Overlaps(layout.Portrait(i)))
                            {FailSmoke("portrait covers plate "+u.id);yield break;}
                    }
                    Debug.Log("MOBILE_PORTRAIT_HUD_PASS five targets, tap identity and plate clearance");
                    player.range=oldRange;
                    localView.units=oldUnits;
                    bool colorOk=true;
                    foreach(string stage in new[]{"mobile-dead","pc-dead","pc-revive"})
                    {
                        touchLayoutSmoke=stage=="mobile-dead";
                        player.alive=stage=="pc-revive";
                        player.hp=player.alive?player.maxHp:0;
                        player.respawn=player.alive?0:12;
                        localView.time+=.2f;
                        battlefield.Sync(localView,options.team,LocalId);
                        yield return null;
                        yield return new WaitForEndOfFrame();
                        SaveFrontFrame(folder,stage,frame=>{
                            int colored=0;
                            for(int y=frame.height/3;y<frame.height*2/3;y+=6)
                            for(int x=frame.width/3;x<frame.width*2/3;x+=6)
                            {
                                var rgb=frame.GetPixel(x,y);
                                if(Mathf.Abs(rgb.r-rgb.g)+Mathf.Abs(rgb.b-rgb.g)>.04f)colored++;
                            }
                            Debug.Log("COLOR_SAMPLE "+stage+" "+colored);
                            if(player.alive?colored<120:colored>30)colorOk=false;
                        });
                    }
                    if(!colorOk){FailSmoke("death grayscale");yield break;}
                    Debug.Log("MOBILE_HUD_PASS controls, map zoom and death");
                    Application.Quit(0);
                    yield break;
                }
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-indicatorSmoke")>=0)
                {
                    var player=Array.Find(localView.units,u=>u.id=="local");
                    Unit Sample(string id,string hero,string team,float x,float z)=>new Unit{
                        id=id,name=id,hero=hero,team=team,kind="hero",alive=true,level=10,face=1,
                        hp=700,maxHp=1000,x=x,z=z,skillCd=new float[3],skillLv=new[]{3,3,2}};
                    var sampleFoe=Sample("foe","chen","E",8,2);
                    var friend=Sample("friend","saria","A",-4,-5);
                    localView.units=new[]{player,sampleFoe,friend,Sample("second","logos","E",12,5)};
                    player.skillLv=new[]{5,5,3};
                    float savedReach=player.range;
                    player.range=13;
                    player.basicAttackCd199=0;
                    player.attack188=null;
                    localView.time+=1;
                    battlefield.Sync(localView,options.team,LocalId);
                    for(int warm=0;warm<16;warm++)yield return null;
                    var picked=battlefield.CursorAttack(screen,battlefield.SmokeTorso(screen,sampleFoe.id),LocalId,false,out _);
                    if(picked?.id!=sampleFoe.id){FailSmoke("PC attack target");yield break;}
                    selected=picked.id;
                    battlefield.NoteCommand(new BattleOrder{type="attack",target=selected,action="cursorAttack"});
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"pc-attack");
                    Debug.Log("PC_ATTACK_GUIDE_PASS "+selected);
                    selected=null;
                    player.range=savedReach;
                    foreach(string hero in new[]{"chen","gladiia","eyja","exusiai","saria","ulpian","texas2","logos","schwarz","haruka"})
                    {
                        player.hero=hero;
                        localView.time+=1;
                        battlefield.Sync(localView,options.team,LocalId);
                        for(int art=0;art<10;art++)yield return null;
                        for(int i=0;i<3;i++)
                        {
                            var guide=CurrentAim(i);
                            bool instant=guide.shape=="self" || guide.shape=="selfCircle" || guide.shape=="buff";
                            aiming=instant?null:"skill";slot=i;
                            if(instant)battlefield.ShowSkillPulse(i,guide);
                            smokeSkillPointer=hero=="haruka" && i==0?battlefield.SmokeTorso(screen,friend.id):
                                hero=="logos" && i==1 || hero=="gladiia" && i==2?battlefield.SmokeTorso(screen,sampleFoe.id):
                                hero=="eyja" && i==1?battlefield.GroundScreen(screen,26,7):battlefield.GroundScreen(screen,10,3);
                            yield return new WaitForEndOfFrame();
                            string key=hero+"-"+i;
                            if(string.IsNullOrEmpty(battlefield.IndicatorHint)){FailSmoke("no guide "+key);yield break;}
                            if(hero=="haruka" && i==0 && battlefield.SmokeHighlightedId!=friend.id)
                            {FailSmoke("ally highlight "+key);yield break;}
                            Debug.Log("INDICATOR "+key+" "+battlefield.IndicatorHint);
                            SaveFrontFrame(folder,key);
                        }
                    }
                    Debug.Log("INDICATORS_PASS 30");
                    var campTarget=Sample("guide-camp",null,"N",-9,4);
                    campTarget.kind="camp";campTarget.camp="red";campTarget.name="野怪";
                    localView.units=new[]{player,sampleFoe,friend,campTarget};
                    player.sumCd=new float[2];
                    localView.time+=1;
                    battlefield.Sync(localView,options.team,LocalId);
                    yield return null;
                    foreach(string spell in summonerIds)
                    {
                        options.summons=new[]{spell,"heal"};
                        slot=0;
                        bool instant=spell=="heal" || spell=="ghost" || spell=="barrier";
                        aiming=instant?null:"summon";
                        if(instant)battlefield.ShowSkillPulse(0,null,spell);
                        smokeSkillPointer=spell=="flash"?battlefield.GroundScreen(screen,18,5):
                            battlefield.SmokeTorso(screen,spell=="smite"?campTarget.id:sampleFoe.id);
                        yield return new WaitForEndOfFrame();
                        if(string.IsNullOrEmpty(battlefield.IndicatorHint)){FailSmoke("summon "+spell);yield break;}
                        string expectedTarget=spell=="smite"?campTarget.id:
                            spell=="ignite" || spell=="exhaust"?sampleFoe.id:null;
                        if(expectedTarget!=null && battlefield.SmokeHighlightedId!=expectedTarget)
                        {FailSmoke("target highlight "+spell);yield break;}
                        Debug.Log("SPELL_GUIDE "+spell+" "+battlefield.IndicatorHint);
                        SaveFrontFrame(folder,"spell-"+spell);
                    }
                    Debug.Log("SUMMON_GUIDES_PASS 7");
                    aiming=null;
                    player.skillCd[1]=3.4f;
                    SkillKeyDown(1,false);
                    yield return new WaitForEndOfFrame();
                    if(aiming!=null || battlefield.IndicatorHint!=null){FailSmoke("cooldown guide");yield break;}
                    SaveFrontFrame(folder,"skill-cooldown");
                    player.sumCd[0]=6;
                    BattleHotkey("summon",0);
                    yield return new WaitForEndOfFrame();
                    if(aiming!=null || battlefield.IndicatorHint!=null){FailSmoke("summon cooldown guide");yield break;}
                    SaveFrontFrame(folder,"summon-cooldown");
                    Debug.Log("COOLDOWN_GUIDES_PASS");
                    Application.Quit(0);
                    yield break;
                }
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-recallSmoke")>=0)
                {
                    Place(-39,-39);
                    ApplyLiveFrame(localMatch.Step(1));
                    Unit Recalling()=>Array.Find(localView.units,u=>u.id=="local");
                    Order(new BattleOrder{type="recall"});
                    foreach(int ticks in new[]{5,45,43})
                    {
                        ApplyLiveFrame(localMatch.Step(ticks));
                        if(!(Recalling().recall?.t>0)){FailSmoke("recall channel");yield break;}
                        yield return null;
                        yield return new WaitForEndOfFrame();
                        SaveFrontFrame(folder,"recall-"+ticks);
                    }
                    Order(new BattleOrder{type="moveTo",x=1,z=1});
                    ApplyLiveFrame(localMatch.Step(1));
                    if(Recalling().recall?.t>0){FailSmoke("cancel channel");yield break;}
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"recall-cancel");
                    ApplyLiveFrame(localMatch.Step(6));
                    Order(new BattleOrder{type="recall"});
                    ApplyLiveFrame(localMatch.Step(100));
                    if(Recalling().recall?.t>0 || Mathf.Abs(Recalling().x)<50){FailSmoke("arrival");yield break;}
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"recall-arrive");
                    ApplyLiveFrame(localMatch.Step(20));
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"recall-clear");
                    Debug.Log("RECALL_EFFECT_PASS channel, cancel, arrive, fade");
                    Application.Quit(0);
                    yield break;
                }
                var mini=MiniRect(screen);
                void CameraStep(bool left=false,bool space=false) =>
                    UpdateCameraGesture(screen,mini,screen.center,left,false,false,space,true,.02f);
                var center=arenaCamera.transform.position;
                if(FreeCamera || !battlefield.CameraLocked){ FailSmoke("default camera"); yield break; }
                var peek=mini.center+Vector2.right*mini.width*.18f;
                ApplyMinimapPress(0,battlefield.MinimapPoint(mini,peek));
                if(arenaCamera.transform.position.x<center.x+10){ FailSmoke("minimap peek"); yield break; }
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"08-minimap-peek");
                CameraStep();
                if(!battlefield.CameraLocked || arenaCamera.transform.position!=center)
                { FailSmoke("minimap release"); yield break; }
                SelectCameraMode(true);
                cameraPreference=-1;
                ApplyMinimapPress(0,battlefield.MinimapPoint(mini,peek));
                CameraStep();
                if(!FreeCamera || battlefield.CameraLocked || arenaCamera.transform.position.x<center.x+10)
                { FailSmoke("free minimap release or saved mode"); yield break; }
                CameraStep(space:true);
                if(!battlefield.CameraLocked || arenaCamera.transform.position!=center)
                { FailSmoke("space recenter"); yield break; }
                CameraStep();
                Place(20,0);
                ApplyLiveFrame(localMatch.Step(1));
                battlefield.Overview=true;
                battlefield.SetCameraScale(1.2f);
                if(battlefield.CameraLocked || arenaCamera.transform.position!=center ||
                    battlefield.Overview || !Mathf.Approximately(battlefield.CameraScale,.82f))
                { FailSmoke("free view drift or zoom"); yield break; }
                CameraStep(space:true);
                if(arenaCamera.transform.position.x<center.x+10){ FailSmoke("follow moving player"); yield break; }
                SelectCameraMode(false);
                Place(0,0);
                ApplyLiveFrame(localMatch.Step(1));
                Debug.Log("CAMERA_MODES_PASS");
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"08-river");
                yield return new WaitForSecondsRealtime(.35f);
                // Preview a partially filled pair of bars without changing the simulation.
                var sampleHero=Array.Find(localView.units,u=>u.id=="local");
                float fullHealth=sampleHero.hp,fullMana=sampleHero.mp;
                sampleHero.hp=sampleHero.maxHp*.28f;
                sampleHero.mp=sampleHero.maxMp*.47f;
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"08-vitals");
                sampleHero.hp=fullHealth;
                sampleHero.mp=fullMana;
                dockMenu=true;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"08-camera-menu");
                dockMenu=false;
                Place(bed.x,bed.z);
                ApplyLiveFrame(localMatch.Step(1));
                var self = Array.Find(localView.units, u => u.id == "local");
                if (Mathf.Abs(self.x-bed.x) > .2f || Mathf.Abs(self.z-bed.z) > .2f || self.basicAttackCd199 <= 0)
                { FailSmoke("brush position and cooldown"); yield break; }
                yield return null;
                var area = DesktopBattleArea(out _);
                AttackNearestInRange(area,area.center);
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"09-brush-range");
                Debug.Log("RIVER_PRESENTATION_PASS");

                // One tap while walking. Advance the real match without any further key presses.
                Place(0,0);
                Order(new BattleOrder {type="training176", action="dummyAdd", x=5, z=1});
                ApplyBattlePress(1,new Point{x=20,z=0},null);
                ApplyLiveFrame(localMatch.Step(1));
                AttackNearestInRange(area,area.center);
                if(!pendingCursorAttack || pointerDrag!=PointerDrag.Move)
                { FailSmoke("early A stopped movement or was dropped"); yield break; }
                for(int tick=0; tick<12 && pendingCursorAttack; tick++)
                {
                    ApplyLiveFrame(localMatch.Step(1));
                    if(ReadCursorAttack())AttackNearestInRange(area,area.center);
                }
                self=Array.Find(localView.units,u=>u.id=="local");
                float stopX=self.x;
                if(stopX<4 || self.basicAttackCd199>1e-8f || pointerDrag!=PointerDrag.None)
                { FailSmoke("A did not wait for cooldown and stop dragging"); yield break; }
                ApplyLiveFrame(localMatch.Step(1));
                self=Array.Find(localView.units,u=>u.id=="local");
                if(Mathf.Abs(self.x-stopX)>.01f || self.attack188?.phase!="windup" || pendingCursorAttack)
                { FailSmoke("ready A did not stop and swing"); yield break; }
                ApplyLiveFrame(localMatch.Step(1));
                self=Array.Find(localView.units,u=>u.id=="local");
                if(self.attack188?.phase!="recovery" || Mathf.Abs(self.x-stopX)>.01f)
                { FailSmoke("buffered A did not launch after 100 ms"); yield break; }
                Debug.Log("BUFFERED_ATTACK_PASS stopX="+stopX);
                int shots=1;
                int swing=self.attack188.id;
                ApplyBattlePress(1,new Point{x=11,z=0},null);
                for(int n=0;n<75 && shots<3;n++)
                {
                    if(PollCursorAttack(n==0,true,false,false,Time.unscaledTime+n*.05f))
                        AttackNearestInRange(area,area.center);
                    ApplyLiveFrame(localMatch.Step(1));
                    self=Array.Find(localView.units,u=>u.id=="local");
                    if(self.attack188?.phase=="windup" && self.attack188.id!=swing)
                    {
                        shots++;
                        swing=self.attack188.id;
                    }
                }
                if(shots!=3 || self.x<stopX+2 || PollCursorAttack(false,false,false,false,Time.unscaledTime+5))
                { FailSmoke("hold A, move and release"); yield break; }
                ApplyLiveFrame(localMatch.Step(32));
                self=Array.Find(localView.units,u=>u.id=="local");
                if(self.attack188?.id!=swing){FailSmoke("stray swing after release");yield break;}
                Debug.Log("HELD_ATTACK_PASS swings="+shots+" x="+self.x);

                // Keep the channel away from approaching enemy bots in mid lane.
                Place(-48,-48);
                Order(new BattleOrder{type="training176",action="gold",op="add",value=3000});
                Order(new BattleOrder{type="recall"});
                ApplyLiveFrame(localMatch.Step(10));
                Unit LocalHero()=>Array.Find(localView.units,u=>u.id=="local");
                if(!LocalHero().autoEquip171 || !(LocalHero().recall?.t>4))
                {FailSmoke("auto shop default or recall start");yield break;}
                Order(new BattleOrder{type="moveTo",x=5,z=0});
                ApplyLiveFrame(localMatch.Step(1));
                if(LocalHero().recall?.t>0){FailSmoke("recall cancel");yield break;}
                Order(new BattleOrder{type="recall"});
                ApplyLiveFrame(localMatch.Step(50));
                if(!(LocalHero().recall?.t>2)){FailSmoke("recall channel");yield break;}
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"10-recall");
                ApplyLiveFrame(localMatch.Step(50));
                self=LocalHero();
                if(self.recall?.t>0 || !(self.autoShop?.bought?.Length>0) || !(self.items?.Length>0) ||
                    Mathf.Abs(self.x)<50 || self.gold>=3000){FailSmoke("recall arrival or auto buy");yield break;}
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"11-fountain");
                deadline=Time.realtimeSinceStartup+5;
                while(Array.Exists(self.items,id=>media.VisibleIcon(id)==null) && Time.realtimeSinceStartup<deadline)
                    yield return null;
                if(Array.Exists(self.items,id=>media.VisibleIcon(id)==null)){FailSmoke("dock icons");yield break;}
                ApplyLiveFrame(localMatch.Step(65));
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"12-equipment-dock");
                SwitchPanel(BattlePanel.Store);
                yield return new WaitForSecondsRealtime(1.4f);
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"13-auto-shop");
                if(shopDraft.Count!=6 || draftEdited){FailSmoke("initial recommended plan");yield break;}
                void Pick(string id)=>PickEquipment(shopCatalog.Find(id).entry,true);
                Pick("arena_3078");Pick("arena_3111");Pick("arena_3053");
                Pick("arena_3078");
                if(shopDraft.Count!=3){FailSmoke("unique build item");yield break;}
                buildSlot=1;
                MoveBuildSlot(-1);
                buildSlot=2;
                RemoveBuildSlot();
                Pick("arena_3065");
                if(string.Join(",",shopDraft)!="arena_3111,arena_3078,arena_3065")
                {FailSmoke("icon build edits");yield break;}
                shopCategory=1;
                buildSlot=1;
                previewItem=shopDraft[1];
                yield return new WaitForSecondsRealtime(.5f);
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"14-edit-order");
                ApplyShopPlan(false);
                ApplyLiveFrame(localMatch.Step(1));
                if(LocalHero().customBuild171?.Length!=3 || !SamePlan(LocalHero().customBuild171))
                {FailSmoke("apply icon build");yield break;}
                SwitchPanel(BattlePanel.None);
                SwitchPanel(BattlePanel.Store);
                yield return null;
                yield return new WaitForEndOfFrame();
                if(draftEdited || shopDraft.Count!=3){FailSmoke("reopen icon shop");yield break;}
                var needed=TrainingQuote("arena_3078",LocalHero().items).Cost;
                if(needed>=shopCatalog.Find("arena_3078").entry.cost)
                {FailSmoke("missing component discount");yield break;}
                Order(new BattleOrder{type="training176",action="gold",op="add",value=3000});
                ApplyLiveFrame(localMatch.Step(16));
                if(Array.IndexOf(LocalHero().items,"arena_3078")<0 || Array.IndexOf(LocalHero().items,"arena_3057")>=0)
                {FailSmoke("shop plan auto purchase");yield break;}
                Debug.Log("SHOP_UPGRADE_PASS due="+needed+" items="+string.Join(",",LocalHero().items));
                ApplyShopPlan(true);
                ApplyLiveFrame(localMatch.Step(1));
                yield return null;
                yield return new WaitForEndOfFrame();
                if(LocalHero().customBuild171?.Length>0 || shopDraft.Count!=6)
                {FailSmoke("restore recommended");yield break;}
                Debug.Log("SHOP_PLAN_PASS icons, order, duplicate, remove, apply, reopen, restore");
                SwitchPanel(BattlePanel.None);
                SetAutoEquip(false);
                ApplyLiveFrame(localMatch.Step(1));
                BeginBattleShopping();
                if(LocalHero().autoEquip171 || autoEquipWanted){FailSmoke("remember disabled shop");yield break;}
                Debug.Log("RECALL_SHOP_PASS bought="+self.items.Length+" gold="+self.gold);

                // Use the real windup, damage, shield and crit path, with deterministic gear.
                for(int sample=0;sample<3;sample++)
                {
                    string gear=sample==1?"['arena_2512','arena_2523','arena_3031','arena_3033']":"[]";
                    call.Invoke(localMatch,new object[]{null,
                        "(()=>{const p=battle.players.find(u=>u.id==='local'),d=battle.units.find(u=>u.trainingDummy176);"+
                        "p.items="+gear+";p.cd=0;d.x=19;d.z=-18;p.x=d.x-6;p.z=d.z;p.dest=null;d.shield="+(sample==2?2000:0)+";battle.stats(p);return 'ok'})()"});
                    ApplyLiveFrame(localMatch.Step(1));
                    var dummy=Array.Find(localView.units,u=>u.trainingDummy176);
                    float before=localView.time;
                    Order(new BattleOrder{type="attack",action="cursorAttack",target=dummy.id,p=new Point{x=dummy.x,z=dummy.z}});
                    CombatEvent contact=null;
                    for(int tick=0;tick<24 && contact==null;tick++)
                    {
                        ApplyLiveFrame(localMatch.Step(1));
                        contact=Array.Find(localView.events,e=>e.from=="local" && e.type=="hit" && e.to==dummy.id && e.time>before);
                    }
                    if(contact==null || (sample==1)!=contact.critical1517 || (sample==2)!=(contact.absorbed171>0))
                    {FailSmoke("impact sample "+sample);yield break;}
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,sample==0?"15-hit":sample==1?"16-crit":"17-shield");
                    ApplyLiveFrame(localMatch.Step(28));
                }
                call.Invoke(localMatch,new object[]{null,
                    "(()=>{const p=battle.players.find(u=>u.id==='local');p.hp=p.maxHp;p.shield=650;p.buffs.shield={t:4};return 'ok'})()"});
                ApplyLiveFrame(localMatch.Step(1));
                if(LocalHero().TotalShield!=650){FailSmoke("shield projection");yield break;}
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"18-shield");
                call.Invoke(localMatch,new object[]{null,
                    "(()=>{const p=battle.players.find(u=>u.id==='local');battle.damage(battle.players.find(u=>u.team!==p.team),p,700,false,true,null,true);return 'ok'})()"});
                ApplyLiveFrame(localMatch.Step(2));
                if(LocalHero().TotalShield>0 || !Array.Exists(localView.events,e=>e.type=="shieldBreak" && e.to=="local"))
                {FailSmoke("shield break event");yield break;}
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"19-shatter");
                Debug.Log("IMPACT_PASS normal, critical, shield, shield break");
                if(activeMap.camps?.Length!=12 || activeMap.objectives?.Length!=2 || localView.jungle163?.timers?.Length!=2)
                {FailSmoke("camp chart or public objective clocks missing");yield break;}
                Order(new BattleOrder {type="training176",action="respawnJungle"});
                var blueSite=Array.Find(activeMap.camps,c=>c.kind=="blue");
                Place(blueSite.x-6,blueSite.z);
                ApplyLiveFrame(localMatch.Step(11));
                var monster=Array.Find(localView.units,u=>u.alive && u.camp=="blue");
                if(monster==null || LocalHero().items?.Length>0)
                {FailSmoke("empty inventory blue camp setup");yield break;}
                CameraStep();
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"20-jungle");
                smokeHoverPoint=battlefield.SmokeTorso(area,monster.id);
                yield return null;
                yield return new WaitForEndOfFrame();
                if(battlefield.HoveredEnemy!=monster.id){FailSmoke("hovering monster body");yield break;}
                SaveFrontFrame(folder,"35-hover-camp");
                smokeHeroesOnly=true;
                yield return null;
                yield return new WaitForEndOfFrame();
                if(battlefield.HoveredEnemy!=null || battlefield.CursorAttack(area,smokeHoverPoint.Value,LocalId,false,out _)?.kind=="camp")
                {FailSmoke("hero targeting selected a camp");yield break;}
                smokeHeroesOnly=false;smokeHoverPoint=null;battlefield.HeroesOnly=false;
                float initialHP=monster.hp;
                AttackNearestInRange(area,area.center);
                ApplyLiveFrame(localMatch.Step(10));
                var damaged=Array.Find(localView.units,u=>u.id==monster.id);
                if(selected!=monster.id || damaged==null || damaged.hp>=initialHP)
                {FailSmoke("A did not damage a camp without equipment");yield break;}
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"21-jungle-hit");
                Debug.Log("JUNGLE_ATTACK_PASS no items, hp="+initialHP+" -> "+damaged.hp);
                // One real attack starts the pull. Observe the same camp through
                // a short excursion, a successful recovery and a full reset.
                Unit BlueCampView()=>Array.Find(localView.units,u=>u.id==monster.id);
                void PullTo(float dx,float dz,int ticks)
                {
                    Place(blueSite.x+dx,blueSite.z+dz);
                    ApplyLiveFrame(localMatch.Step(ticks));
                    CameraStep();
                }
                PullTo(-20,-8,44);
                var chasing=BlueCampView();
                if(chasing?.leash170?.engaged!=true || !chasing.leash170.nearEdge || chasing.leash170.losing || chasing.leash170.r!=23 ||
                    chasing.leash170.x!=blueSite.x || chasing.x>=blueSite.x-6)
                {FailSmoke("camp pursuit and anchored leash");yield break;}
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"23-pull");
                PullTo(-24,-9,32);
                var warning=BlueCampView()?.leash170;
                if(warning?.losing!=true || Mathf.Abs(warning.patience-.5f)>.04f || Mathf.Abs(warning.remaining-1.6f)>.01f)
                {FailSmoke("camp patience");yield break;}
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"24-leash-warning");
                PullTo(-20,-8,8);
                if(BlueCampView()?.leash170?.patience!=1 || BlueCampView()?.leash170?.engaged!=true)
                {FailSmoke("recover aggro");yield break;}
                call.Invoke(localMatch,new object[]{null,"battle.units.find(u=>u.id==='"+monster.id+"').hp=900;'ok'"});
                PullTo(-24,-9,48);
                if(BlueCampView()?.leash170?.losing!=true || BlueCampView()?.leash170?.engaged!=true)
                {FailSmoke("camp dropped aggro before 3.2 seconds");yield break;}
                var urgent=BlueCampView().leash170;
                if(Mathf.Abs(urgent.remaining-.8f)>.01f){FailSmoke("urgent leash countdown");yield break;}
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"32-leash-urgent");
                PullTo(-24,-9,19);
                if(BlueCampView()?.leash170?.returning!=true)
                {FailSmoke("camp did not disengage");yield break;}
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"25-return");
                // Place() normally reserves .4 s of cooldown for the earlier input tests.
                Place(blueSite.x-18,blueSite.z-7);
                call.Invoke(localMatch,new object[]{null,"battle.players.find(u=>u.id==='local').cd=0;'ok'"});
                ApplyLiveFrame(localMatch.Step(1));
                CameraStep();
                yield return null;
                yield return new WaitForEndOfFrame();
                if(!battlefield.SmokeCampPick(area,monster.id,options.team,out var barPoint))
                {FailSmoke("camp click at nameplate or feet");yield break;}
                AttackNearestInRange(area,barPoint);
                ApplyLiveFrame(localMatch.Step(11));
                var caught=BlueCampView();
                if(caught?.leash170?.engaged!=true || caught.leash170.returning || caught.hp>=initialHP || caught.x>=blueSite.x-6)
                {FailSmoke($"failed to intercept returning camp hp={caught?.hp} x={caught?.x} selected={selected} cd={LocalHero().basicAttackCd199}");yield break;}
                Debug.Log("CAMP_INTERCEPT_PASS plate, feet, A and partial health");
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"33-catch");
                PullTo(-24,-9,67);
                PullTo(-24,-9,28);
                var resetCamp=BlueCampView();
                if(resetCamp==null || resetCamp.hp!=initialHP || resetCamp.leash170.returning || resetCamp.leash170.engaged ||
                    Mathf.Abs(resetCamp.x-blueSite.x)>.01f || Mathf.Abs(resetCamp.z-blueSite.z)>.01f)
                {FailSmoke("camp home and heal");yield break;}
                Debug.Log("CAMP_LEASH_PASS pull, grace, re-engage, reset, heal");
                var pit=Array.Find(activeMap.objectives,o=>o.epic163=="dragon");
                Place(pit.x+12,pit.z);
                ApplyLiveFrame(localMatch.Step(6));
                CameraStep();
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"22-dragon");
                Order(new BattleOrder{type="training176",action="controls",ai=false,minions=false,jungle=true});
                Order(new BattleOrder{type="training176",action="respawnJungle"});
                ApplyLiveFrame(localMatch.Step(3));
                void ClearCamp(string kind)
                {
                    call.Invoke(localMatch,new object[]{null,
                        "(()=>{const p=battle.players.find(u=>u.id==='local'),c=battle.units.find(u=>u.camp==='"+kind+"');"+
                        "p.x=c.home.x-5;p.z=c.home.z;p.dest=null;battle.damage(p,c,999999,false,true);return 'ok'})()"});
                    ApplyLiveFrame(localMatch.Step(8));
                    CameraStep();
                }
                ClearCamp("blue");
                if(!(LocalHero().buffs?.blue?.t>0) || !Array.Exists(localView.campTimers163,c=>c.kind=="blue" && c.seconds==300))
                {FailSmoke("blue camp kill, effect or timer");yield break;}
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"26-blue-buff");
                ClearCamp("red");
                if(!(LocalHero().buffs?.red?.t>0 && LocalHero().buffs?.blue?.t>0) ||
                    !Array.Exists(localView.campTimers163,c=>c.kind=="red" && c.seconds==300))
                {FailSmoke("two camp buffs");yield break;}
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"27-dual-buff");
                var strip=BuffBounds(BattleDock(area),LocalHero());
                smokeBuffPointer=BuffTile(strip,0).center;
                if(strip.width==0 || WorldInput(area,smokeBuffPointer.Value))
                {FailSmoke("buff bar missing or allowed world input");yield break;}
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"29-buff-tooltip");
                smokeBuffPointer=null;
                call.Invoke(localMatch,new object[]{null,
                    "(()=>{const p=battle.players.find(u=>u.id==='local');p.buffs.blue.t=.1;"+
                    "battle.units.find(u=>u.camp==='blue').respawn=9;return 'ok'})()"});
                Place(0,0);
                ApplyLiveFrame(localMatch.Step(28));
                CameraStep();
                if(LocalHero().buffs?.blue?.t>0 || !(LocalHero().buffs?.red?.t>0) ||
                    !Array.Exists(localView.campTimers163,c=>c.kind=="blue" && c.seconds==8))
                {FailSmoke("buff expiry and countdown");yield break;}
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"28-red-buff");
                Order(new BattleOrder{type="training176",action="respawnJungle"});
                ApplyLiveFrame(localMatch.Step(2));
                if(localView.campTimers163?.Length>0){FailSmoke("camp countdown persisted after respawn");yield break;}
                Debug.Log("CAMP_TIMER_PASS kills, dual buffs, expiry, countdown and forced respawn");
                call.Invoke(localMatch,new object[]{null,
                    "(()=>{const p=battle.players.find(u=>u.id==='local'),e=battle.players.find(v=>v.team!==p.team&&v.alive&&v.hero!=='mudrock'&&!v.trainingDummy176);"+
                    "e.x=p.x+7;e.z=p.z+1;e.dest=null;return 'ok'})()"});
                ApplyLiveFrame(localMatch.Step(2));
                CameraStep();
                yield return null;
                yield return new WaitForEndOfFrame();
                var foe=Array.Find(localView.units,u=>u.kind=="hero" && u.team!=options.team && u.alive && !u.trainingDummy176 &&
                    Mathf.Abs(u.x-LocalHero().x-7)<2 && Mathf.Abs(u.z-LocalHero().z-1)<2);
                if(foe==null){FailSmoke("hero hover setup");yield break;}
                smokeHoverPoint=battlefield.SmokeTorso(area,foe.id);
                smokeHeroesOnly=true;
                yield return null;
                yield return new WaitForEndOfFrame();
                if(battlefield.HoveredEnemy!=foe.id || battlefield.PickTarget(area,smokeHoverPoint.Value,options.team,false,true)?.id!=foe.id)
                {FailSmoke("enemy hero hover and click");yield break;}
                SaveFrontFrame(folder,"36-heroes-only");
                smokeHoverPoint=null;smokeHeroesOnly=false;battlefield.HeroesOnly=false;
                Debug.Log("HERO_TARGET_PASS enemy outline, camp filter, hero selection");
                call.Invoke(localMatch,new object[]{null,
                    "(()=>{const p=battle.players.find(u=>u.id==='local'),e=battle.players.find(v=>v.team!==p.team&&v.alive&&v.hero!=='mudrock');"+
                    "e.x=p.x+3;e.z=p.z;e.buffs.red={t:4};e.buffs.blue={t:6};battle.damage(p,e,999999,false,true);return 'ok'})()"});
                ApplyLiveFrame(localMatch.Step(2));
                var inherited=LocalHero().statusBuffs;
                if(inherited==null || !Array.Exists(inherited,b=>b.key=="red" && b.t>89) ||
                    !Array.Exists(inherited,b=>b.key=="blue" && b.t>89))
                {FailSmoke("kill did not refresh both jungle buffs");yield break;}
                smokeBuffPointer=BuffTile(BuffBounds(BattleDock(area),LocalHero()),1).center;
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"30-buff-inherit");
                if(!media.eliminations.Exists(k=>k.hit.from==LocalId && k.personal && k.hit.kill163!=null))
                {FailSmoke("missing credited elimination");yield break;}
                int notices=media.eliminations.Count;
                media.Play(localView,LocalId);
                if(notices!=media.eliminations.Count){FailSmoke("duplicate announcement");yield break;}
                Debug.Log("KILL_NOTICE_PASS local credited kill, repeat suppressed");
                smokeBuffPointer=null;
                call.Invoke(localMatch,new object[]{null,
                    "(()=>{const p=battle.players.find(u=>u.id==='local');p.buffs.red.t=4;"+
                    "p.buffs.haste={t:4};p.buffs.guard={t:4};battle.jungle163.teams[p.team]={fire:2,water:1,ice:1,earth:1,electric:1};"+
                    "return 'ok'})()"});
                Order(new BattleOrder{type="recall"});
                ApplyLiveFrame(localMatch.Step(1));
                if(LocalHero().statusBuffs.Length<9 || !(LocalHero().recall?.t>0))
                {FailSmoke("stacked buffs during recall");yield break;}
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"31-buff-recall");
                Debug.Log("BUFF_HUD_PASS timer, hover hit testing, kill refresh, inheritance and recall");
                call.Invoke(localMatch,new object[]{null,
                    "(()=>{const p=battle.players.find(u=>u.id==='local'),e=battle.players.find(v=>v.team!==p.team&&v.alive&&v.hero!=='mudrock'&&!v.trainingDummy176);"+
                    "e.x=p.x+4;e.z=p.z;battle.damage(p,e,999999,false,true);return 'ok'})()"});
                ApplyLiveFrame(localMatch.Step(5));
                if(!media.eliminations.Exists(k=>k.personal && k.hit.kill163?.multi>=2))
                {FailSmoke("missing multi kill");yield break;}
                // Give the asynchronously loaded portraits time to appear before capture.
                yield return new WaitForSecondsRealtime(.15f);
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"34-multi");
                CloseLocal();
                soakActive = soakDrain = false;
            }
            PlayerPrefs.DeleteKey(controlPrefsKey);
            PlayerPrefs.DeleteKey(cameraPrefsKey);
            PlayerPrefs.DeleteKey(autoEquipPrefsKey);
            PlayerPrefs.Save();
            Debug.Log("FRONT_END_PASS loading, alias, login, quick entry, first setup, native roster, settings, training hit and return");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#else
            // Reuse the initialized render surface to compare crowded HUD captures
            // immediately after the individual impact and display checks.
            var args=Environment.GetCommandLineArgs();
            int fight=Array.IndexOf(args,"-fightFixture");
            if(fight>=0 && fight+1<args.Length)
                yield return RunSimulationSmoke(ExerciseTeamfight(args[fight+1],folder));
            else Application.Quit(0);
#endif
        }

        bool CheckLessonGesture()
        {
            var layout = new MobileBattleLayout(new Rect(0,0,720,180),new Rect(0,180,720,0),default);
            var start = layout.Skill(1).center;
            var at = start + Vector2.up * 35;
            var stick = layout.Pad.center + Vector2.right * 30;
            void Sample(params BattleTouch[] touches) => UpdateTouchLesson(layout,touches,touches.Length);
            Sample(new BattleTouch(8,TouchPhase.Began,stick),new BattleTouch(2,TouchPhase.Began,start));
            if (lessonSlot != 1 || lessonTouch.Move.x < .5f) return false;
            Sample(new BattleTouch(2,TouchPhase.Moved,at),new BattleTouch(8,TouchPhase.Stationary,stick));
            if (!lessonTouch.Dragging || !lessonTouch.CanCast(layout)) return false;
            Sample(new BattleTouch(2,TouchPhase.Ended,at));
            if (lessonSlot != -1 || lessonTouch.Move != Vector2.zero || lessonAim != at - start) return false;
            Sample(new BattleTouch(3,TouchPhase.Began,start));
            Sample(new BattleTouch(3,TouchPhase.Ended,layout.Cancel.center));
            return lessonSlot == -1 && lessonAim == Vector2.zero && !lessonTouch.CapturingSkill;
        }

        static void SaveFrontFrame(string folder, string name, Action<Texture2D> check = null)
        {
            var frame = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            try
            {
                frame.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                frame.Apply();
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), frame.EncodeToPNG());
                check?.Invoke(frame);
            }
            finally { Destroy(frame); }
        }
    }
}
#endif

