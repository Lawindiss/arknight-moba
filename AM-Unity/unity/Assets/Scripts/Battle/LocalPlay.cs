using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace AshLan
{
    [Serializable] public class BattleOrder
    {
        public string type, target, action, op, id;
        public string lane,grantId,form;
        public bool ai,minions,jungle;
        public string[] items;
        public int i, slot, value,tier;
        public bool enabled;
        public bool autoAttack199, resumeMove;
        public float x, z;
        public Point p;

        // JsonUtility writes a null string as "". The rules distinguish
        // an absent target (pick automatically) from an invalid explicit ID.
        [Serializable] struct AutomaticAttack
        {
            public string type;
            public bool autoAttack199;
            public Point p;
        }

        public string CommandJson()
        {
            if (type == "attack" && autoAttack199 && string.IsNullOrEmpty(target))
                return JsonUtility.ToJson(new AutomaticAttack {type = type, autoAttack199 = true, p = p});
            return JsonUtility.ToJson(this);
        }
    }

    public sealed partial class LanClient
    {
        EmbeddedMatch localMatch;
        Battlefield battlefield;
        MapData activeMap;
        NativeRoom nativeRoom;
        string hostAddress="127.0.0.1";
        string LocalId => room!=null?id:nativeRoom?.PlayerId??"local";
        readonly MatchOptions options = new MatchOptions { grandSanctuary=true };
        Snapshot localView;
        double tickDebt;
        int roomSteps;
        bool roomInput;
        // At most one unpublished step. Inputs share the VM's FIFO so an order
        // submitted during a tick is applied before the following tick.
        Task<Snapshot> pendingStep;
        readonly Queue<(Task<bool> result,string type,int slot)> orderResults=
            new Queue<(Task<bool>,string,int)>();
        bool scheduledBattle;
        Action afterScheduledStep;
        readonly Queue<Task<bool>> remoteOrders=new Queue<Task<bool>>();
        Vector2 selectScroll, storeScroll;
        bool store,tactics,score;
        const string ShopSearchControl="battle-shop-search";
        bool storeTextFocused,releasePanelFocus;
        enum BattlePanel { None, Store, Score, Tactics }

        void SwitchPanel(BattlePanel panel)
        {
            CancelPointerDrag();
            panelFinger=-1;
            if(TouchInterface){EndTouchPan();mobileTouches.Reset(Input.touchCount>0);ResetTouchAttack();}
            dockMenu=false;
            store=panel==BattlePanel.Store && !store;
            score=panel==BattlePanel.Score && !score;
            tactics=panel==BattlePanel.Tactics && !tactics;
            if(store || score || tactics)aiming=null;
            if(storeTextFocused)releasePanelFocus=true;
            storeTextFocused=false;
        }

        void ReadPanelKeys(bool escape,bool scoreboardKey,bool shopKey)
        {
            if(escape){aiming=null;SwitchPanel(BattlePanel.None);return;}
            if(store && storeTextFocused)return;
            if(scoreboardKey)SwitchPanel(BattlePanel.Score);
            else if(shopKey)SwitchPanel(BattlePanel.Store);
        }

        void ResetBattlePanels()
        {
            SwitchPanel(BattlePanel.None);
            query="";
            ResetShopEditor();
            shopCatalog.Clear();
            storeScroll=tacticsScroll=scoreScroll=Vector2.zero;
        }

        void RememberStoreFocus(string control)
        {
            storeTextFocused=store && control==ShopSearchControl;
        }
        Vector2 tacticsScroll;
        string aiming, query = "";
        int slot;
        MovementInput movement;
        bool cancelMovement;
        readonly string[] summonerIds = {"flash","ignite","heal","ghost","barrier","exhaust","smite"};

        void OpenLocal()
        {
            try {
                localMatch = new EmbeddedMatch(true,false,matchSettings); notice = "";
                ConfigureCatalog();
            }
            catch (Exception e)
            {
                localMatch?.Dispose();
                localMatch = null;
                notice = e.Message;
                Debug.LogException(e);
            }
        }

        void ConfigureCatalog()
        {
            LoadCustomMaps();
            if (frontCatalog != null)
            {
                var maps = localMatch.Catalog.maps.ToDictionary(m => m.id);
                var displayOrder = frontCatalog.maps.Select(m => m.id).Where(maps.ContainsKey);
                localMatch.Catalog.maps = displayOrder.Union(localMatch.Catalog.maps.Select(m => m.id))
                    .Select(id => maps[id]).ToArray();
                frontCatalog.maps = localMatch.Catalog.maps;
            }
            options.unlocked=PlayerPrefs.GetInt("theresisTrial")==1;
            if(options.unlocked)
            {
                var heroes=localMatch.Catalog.heroes;
                Array.Resize(ref heroes,heroes.Length+1);
                heroes[heroes.Length-1]=localMatch.UnlockedHero();localMatch.Catalog.heroes=heroes;
            }
        }

        ResourceRequest roomArenaAsset;
        readonly HashSet<string> roomHeroes=new HashSet<string>();
        readonly List<ResourceRequest> roomLoads=new List<ResourceRequest>();
        bool roomStaged;

        void WarmRoom(string map,Seat[] seats=null)
        {
            if(nativeRoom?.InternetCode==null || nativeRoom.Playing || battlefield!=null)return;
            if(roomLoads.Count==0)
            {
                roomLoads.Add(Resources.LoadAsync<Shader>(BattleEffectPool.ShaderPath));
                media.QueueDockIcons(roomLoads,options.hero,options.summons);
            }
            if(roomArenaAsset==null && (map=="prts-duel149h" || map=="sanctuary-forest-185" || map=="summoners-rift-14-1"))
                roomArenaAsset=Resources.LoadAsync<GameObject>("Battlefields/"+map);
            void Queue(string hero)
            {
                if(string.IsNullOrEmpty(hero) || roomHeroes.Count>=10 || !Array.Exists(BattleCatalog.heroes,h=>h.id==hero) ||
                    !roomHeroes.Add(hero))return;
                roomLoads.Add(Resources.LoadAsync<TextAsset>("Actors/"+hero));
                roomLoads.Add(Resources.LoadAsync<GameObject>("Operators/"+hero));
            }
            Queue(options.hero);
            if(seats!=null)foreach(var seat in seats)Queue(seat.hero);
        }

        void ReleaseRoomArt()
        {
            roomHeroes.Clear();
            roomLoads.Clear();
            roomArenaAsset=null;
            if(roomStaged)ReleaseDeploymentArt();
            roomStaged=false;
        }

        ArenaArt RoomArena(MapData map)
        {
            if(!roomStaged || loadingArena==null || !loadingArena.isDone || loadingArena.Result?.Length!=1)return null;
            var instance=loadingArena.Result[0];
            return instance!=null && instance.mapId==map.id?instance:null;
        }

        void BeginLocal()
        {
            try
            {
                var map=nativeRoom?.Host==true?localMatch.BeginRoom(options):localMatch.Begin(options);
                PrepareLocalField(map,RoomArena(map));
                ReleaseRoomArt();
                CommitLocalView(localMatch.Step(0));
            }
            catch (Exception e) { notice = e.Message; Debug.LogException(e); }
        }

        void PrepareLocalField(MapData map,ArenaArt prepared=null)
        {
            activeMap=map;
            StartRecording();
            // Authored battlefields already own their ground sprite and minimap.
            // Keep the procedural floor for custom maps and missing art.
            var asset=string.IsNullOrEmpty(map.id)?null:Resources.Load<GameObject>("Battlefields/"+map.id);
            var prefab=asset==null?null:asset.GetComponent<ArenaArt>();
            if(prefab==null)arena.Configure(map);
            else arena.Clear();
            OpenBattlefield(map,prepared);
        }

        void OpenBattlefield(MapData map,ArenaArt prepared=null)
        {
            battlefield=new Battlefield(arenaCamera,map,arena.Texture,prepared){SmoothMovement=true,MinimapMedia=media};
            // Input runs before the first HUD repaint. Both must use the same camera.
            FitBattleViewport(Screen.height/InterfaceScale);
        }

        void FitBattleViewport(float height) =>
            battlefield.Viewport(new Rect(0,0,1,1),(DockHeight+DockGap)/Mathf.Max(1,height));

        void CommitLocalView(Snapshot view)
        {
            localView=view;
            scheduledBattle=room==null && (nativeRoom==null || nativeRoom.Host) && localMatch.CanSchedule;
            afterScheduledStep=null;
            if(scheduledBattle)
            {
                // Capture the room and VM for this match only. Publish on the VM
                // thread as soon as a tick is ready, ahead of the next render.
                if(nativeRoom!=null)
                {
                    var host=nativeRoom;
                    var engine=localMatch;
                    afterScheduledStep=()=>host.Publish(engine);
                }
                if(recording!=null)localMatch.ArchiveStep=WriteReplayPart;
            }
            media.Reset();
            battlefield.Sync(localView,options.team,LocalId);
            ConfigureBattleCamera();
            PrepareMatchAssets();
            tickDebt = 0;
            roomSteps=0;
            roomInput=false;
            movement = default;
            notice = "";
            BeginBattleShopping();
        }

        void PrepareMatchAssets()
        {
            StartCoroutine(PrepareWave(battlefield));
            StartCoroutine(PrepareLineup(battlefield,localView.roster));
            StartCoroutine(PrepareAudio(battlefield,localView.roster));
        }

        void BeginGuestView()
        {
            ConfigureBattleCamera();
            media.Prime(localView,LocalId);
            PrepareMatchAssets();
            BeginBattleShopping();
        }

        // Guests and matches without a deployment screen receive the same
        // warmup, paced one public roster entry at a time.
        System.Collections.IEnumerator PrepareLineup(Battlefield field,Unit[] roster)
        {
            foreach(var seat in roster??Array.Empty<Unit>())
            {
                if(field!=battlefield)yield break;
                var hero=seat?.hero;
                if(string.IsNullOrEmpty(hero) || field.HasArt(hero))continue;
                var metadata=Resources.LoadAsync<TextAsset>("Actors/"+hero);
                yield return Resources.LoadAsync<GameObject>("Operators/"+hero);
                if(!metadata.isDone)yield return metadata;
                if(field!=battlefield)yield break;
                field.PrepareHeroArt(hero);
                yield return null;
            }
        }

        IEnumerable<string> CommonArt()
        {
            foreach(string key in new[]{"meleeA","meleeE","rangedA","rangedE","siegeA","siegeE"})
                yield return "Units/"+key;
            if(lanes!=null)yield break;
            if(localView?.roster!=null && Array.Exists(localView.roster,u=>u?.hero=="silence2"))
                yield return "Units/medicalDrone";
            if(activeMap?.id!="sanctuary-forest-185" && activeMap?.id!="summoners-rift-14-1")yield break;
            foreach(string key in new[]{"blue","red","wolf","raptor","gromp","golem"})
                yield return "Neutrals/"+key;
        }

        System.Collections.IEnumerator PrepareWave(Battlefield field)
        {
            foreach(string path in CommonArt())
            {
                if(field!=battlefield)yield break;
                var metadata=Resources.LoadAsync<TextAsset>(path);
                yield return Resources.LoadAsync<Texture2D>(path);
                if(!metadata.isDone)yield return metadata;
                if(field!=battlefield)yield break;
                var frames=field.PrepareCommonFrames(path);
                while(field==battlefield && frames.MoveNext())yield return frames.Current;
                yield return null;
            }
        }

        System.Collections.IEnumerator PrepareAudio(Battlefield field,Unit[] roster)
        {
            foreach(string path in media.MatchClips(roster))
            {
                if(field!=battlefield)yield break;
                var request=Resources.LoadAsync<AudioClip>(path);
                yield return request;
                if(field!=battlefield)yield break;
                media.PrepareClip(path,request.asset as AudioClip);
            }
        }

        void CloseLocal()
        {
            ReleaseRoomArt();
            CancelDeployment();
            scheduledBattle=false;
            afterScheduledStep=null;
            remoteOrders.Clear();
            pendingStep=null;
            orderResults.Clear();
            CloseRulesDuel();
            rulesTraining?.Dispose();
            rulesTraining = null;
            FinishRecording();media?.Reset();playingReplay=null;library=false;webSetup=false;
            mobileTouches.Reset();movement=default;cancelMovement=false;touchWindup=false;
            draftView=null;
            rawMap=null;grabbed=null;
            nativeRoom?.Dispose();nativeRoom=null;options.seats=null;
            battlefield?.Dispose();battlefield=null;
            if (frontCatalog != null && localMatch?.Catalog != null)
            {
                frontCatalog.maps = localMatch.Catalog.maps;
                var trialHero = Array.Find(frontCatalog.heroes, h => h.id == "theresis");
                if (trialHero != null) trialHero.unavailable = PlayerPrefs.GetInt("theresisTrial") != 1;
            }
            localMatch?.Dispose(); localMatch = null; localView = null;
            ResetBattlePanels();
            aiming = null; selected = null; notice = "";
            arena.Clear();
        }

        void LateUpdate()
        {
            // A mobile decode submitted in Update may already be available
            // before rendering. Never wait for it or render two views per frame.
            try { nativeRoom?.PresentGuestFrame(); }
            catch(Exception e){CloseLocal();notice=e.Message;return;}
#if UNITY_ANDROID && !UNITY_EDITOR
            SampleMobileBattle();
#endif
            battlefield?.AnimateOperators(playingReplay!=null?(float?)replayTime:null);
            UpdateEnemyHover();
        }

        void ApplyLiveFrame(Snapshot view,int steps=1,bool publish=true)
        {
            if(!scheduledBattle && nativeRoom?.Host==true && (publish || !string.IsNullOrEmpty(view.winner)))
                nativeRoom.Publish(localMatch);
            localView=view;
            battlefield.Sync(view,options.team,LocalId);
            media.Play(view,LocalId);
            if(!scheduledBattle && recording!=null)WriteReplayPart(steps);
            var result=view.theresisTrial?.completion;
            if(options.trial && result?.winner=="A" && result.source=="baseDeath" && result.baseId=="baseE" && result.playerId=="local")
            { PlayerPrefs.SetInt("theresisTrial",1);PlayerPrefs.Save(); }
        }

        void CollectLiveFrame()
        {
            while(remoteOrders.Count!=0 && remoteOrders.Peek().IsCompleted)
                remoteOrders.Dequeue().GetAwaiter().GetResult();
            while(orderResults.Count!=0 && orderResults.Peek().result.IsCompleted)
            {
                var order=orderResults.Dequeue();
                ShowOrderResult(order.result.GetAwaiter().GetResult(),order.type,order.slot);
            }
            if(pendingStep!=null && pendingStep.IsCompleted)
            {
                var frame=pendingStep.GetAwaiter().GetResult();
                pendingStep=null;
                ApplyLiveFrame(frame);
            }
        }

        void AdvanceLiveMatch()
        {
#if UNITY_STANDALONE_WIN
            if(soakDrain)return;
#endif
            // Collect first, then enqueue this frame's inputs ahead of its tick.
            // Cap accumulated debt as before, without rounding away a due tick.
            // Deployment can take hundreds of milliseconds in the editor. Its
            // loading frame and the first VM warm-up are not elapsed play time.
            bool opening = scheduledBattle && localView.time==0;
            if(opening && pendingStep!=null)return;
            bool host=nativeRoom?.Host==true;
            double step=host?1.0/EmbeddedMatch.RoomHz:.05;
            tickDebt=Math.Min(tickDebt+Time.unscaledDeltaTime,opening ? step : .25);
            if(pendingStep!=null)return;
            int steps=Math.Min(movement.ReleasePending ? 1 : 5,(int)Math.Floor((tickDebt+.000001)/step));
            if(steps<1)return;
            tickDebt-=steps*step;
            // Keep the simulation at 40 Hz even when the relay needs fewer views.
            bool publish=true;
            if(host)
            {
                publish=nativeRoom.PublishDue(ref roomSteps,steps,roomInput);
                roomInput=false;
            }
            if(scheduledBattle)pendingStep=localMatch.ScheduleLiveStep(steps,afterScheduledStep,publish);
            else ApplyLiveFrame(localMatch.Step(steps),steps,publish);
            if(movement.AfterTick())Order(new BattleOrder{type="move"});
        }

        void OnApplicationFocus(bool focused)
        {
            if(!focused)
            {
                battlefield?.CancelMapPing();
                cancelMovement=true;ResetCursorAttack();CancelPointerDrag();
                if(playingReplay==null && !duelSetup && (localView!=null || rulesTraining!=null))EndCameraGesture();
            }
            if(Application.isMobilePlatform)MobileActivation(false,!focused);
        }

#if UNITY_EDITOR_WIN
        void UpdateEditorFrameRate(bool focused, bool foreground)
        {
            // The Game view can keep drawing a full-resolution menu even with
            // Unity in the background. Keep matchmaking and deployment at 60.
            bool idle=!foreground && frontReady && !frontTransition && battlefield==null &&
                room==null && nativeRoom==null && draftView==null && !busy;
            bool active=battlefield!=null && foreground && focused && !Application.isBatchMode && playingReplay==null &&
                (rulesTraining!=null || (localView!=null && string.IsNullOrEmpty(localView.winner)));
            int target=active?120:idle?20:60;
            if(Application.targetFrameRate!=target)Application.targetFrameRate=target;
        }
#endif

        void Update()
        {
            if(mobileGate.Paused)return;
            if(battlefield!=null)
                battlefield.HeroesOnly=!Application.isMobilePlatform && Application.isFocused && Input.GetKey(KeyCode.BackQuote);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(Input.GetKeyDown(KeyCode.F11))ToggleFullscreen();
#endif
#if UNITY_EDITOR_WIN
            // Entering Play from the background can leave Game view focused
            // even while another application owns the desktop.
            bool foreground=UnityEditorInternal.InternalEditorUtility.isApplicationActive;
            UpdateEditorFrameRate(Application.isFocused, foreground);
            if(!foreground && battlefield!=null)cancelMovement=true;
#endif
            if (deployment!=null) return;
            if (rulesTraining != null)
            {
                UpdateRulesTraining();
                return;
            }
            if(playingReplay!=null)
            {
                if(!pausedReplay && replayTime<replayInfo.duration)
                    try{Seek(replayTime+Time.unscaledDeltaTime*ReplaySpeeds[replaySpeed],true);}catch(Exception e){CloseLocal();notice=e.Message;}
                return;
            }
            if(nativeRoom!=null)
            {
                try
                {
                    nativeRoom.Pump();
                    if(nativeRoom.InternetCode!=null && !nativeRoom.Host && nativeRoom.PlayerId==null && !string.IsNullOrEmpty(notice))
                    {
                        ReleaseRoomArt();
                        nativeRoom.Dispose();
                        nativeRoom=null;
                        return;
                    }
                    if(!nativeRoom.Playing && !roomStaged && roomArenaAsset?.isDone==true)
                    {
                        roomStaged=true;
                        StageArena(roomArenaAsset.asset as GameObject);
                    }
                    if(nativeRoom.Reconnecting)battlefield?.ResetGuestMotion();
                }
                catch(Exception e){CloseLocal();notice=e.Message;return;}
            }
            if(room!=null && room.phase=="playing" && webMap!=null && snapshot?.units!=null && snapshot!=localView)
            {
                bool initial=battlefield==null;
                if(initial){activeMap=webMap;OpenBattlefield(webMap);}
                localView=snapshot;battlefield.Sync(localView,options.team,LocalId);
                if(initial)BeginGuestView();else media.Play(localView,LocalId);
            }
            if(room==null && draftView!=null && Time.unscaledTime>=draftRefresh)
            { draftRefresh=Time.unscaledTime+.3f;AdvanceDraft(); }
            if (localView == null || !string.IsNullOrEmpty(localView.winner)) return;
            bool localTicks=room==null && (nativeRoom==null || nativeRoom.Host);
            try
            {
                if(localTicks)
                {
                    CollectLiveFrame();
                    if(!string.IsNullOrEmpty(localView.winner))return;
                }
                ReadBattleControls(localTicks);
                if(localTicks)AdvanceLiveMatch();
            }
            catch (Exception e) { CloseLocal(); notice = e.Message; Debug.LogException(e); }
        }

        void ReadBattleControls(bool localTicks)
        {
#if UNITY_STANDALONE_WIN
            if(soakActive)return;
#elif UNITY_ANDROID && !UNITY_EDITOR
            if(androidPairLog!=null)return;
#endif
            DropCoolingAim();
            bool escape=Input.GetKeyDown(KeyCode.Escape);
            ReadPanelKeys(escape,Input.GetKeyDown(KeyCode.Tab),
                Input.GetKeyDown(MouseScheme ? KeyCode.P : KeyCode.B));
            bool panelTap=false;
            if(Application.isMobilePlatform && !store && !tactics && !cancelMovement && !mobileGate.Blocked && !escape)
                panelTap=ReadBattleTouches();
            else panelFinger=-1;
            bool blocked=store || tactics || score || cancelMovement || mobileGate.Blocked || panelTap ||
                (Application.isMobilePlatform && (dockMenu || escape));
            ReadBattleCamera(blocked || escape);
            if(cancelMovement)DismissDesktopAim(Time.frameCount);
            cancelMovement=false;
            if(blocked){CancelPointerDrag();mobileTouches.Reset(Application.isMobilePlatform && Input.touchCount>0);}
            Vector2 dir=blocked ? Vector2.zero : Vector2.ClampMagnitude(mobileTouches.Move + KeyboardDirection(), 1);
            if(movement.Read(dir,Time.unscaledTime,localTicks,blocked))
                Order(new BattleOrder{type="move",x=dir.x,z=dir.y});
            if(battlefield.ChoosingMapPing || pingInputFrame==Time.frameCount)return;
            if(!blocked && !TouchInterface && Input.GetKeyDown(KeyCode.M))largeMini=!largeMini;
            if (blocked || CancelDesktopInput(escape)) { ResetCursorAttack(); return; }
            bool learn=Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            if (Input.GetKeyDown(KeyCode.Q)) SkillKeyDown(0,learn);
            if (Input.GetKeyDown(MouseScheme ? KeyCode.W : KeyCode.E)) SkillKeyDown(1,learn);
            if (Input.GetKeyDown(MouseScheme ? KeyCode.E : KeyCode.R)) SkillKeyDown(2,learn);
            if (Input.GetKeyDown(MouseScheme ? KeyCode.D : KeyCode.F)) BattleHotkey("summon",0);
            if (Input.GetKeyDown(MouseScheme ? KeyCode.F : KeyCode.G)) BattleHotkey("summon",1);
            if (Input.GetKeyDown(MouseScheme ? KeyCode.B : KeyCode.T) || (!MouseScheme && Input.GetKeyDown(KeyCode.Y)))
            {
                Order(new BattleOrder {type="recall"});
                return;
            }
            bool cursorAttack=ReadCursorAttack();
            if(aiming==null && (cursorAttack || Input.GetKeyDown(KeyCode.V)) && suppressLeftFrame!=Time.frameCount && !Input.GetMouseButtonDown(0))
            {
                var area=DesktopBattleArea(out var cursor);
                if(cursorAttack)AttackNearestInRange(area,cursor);
                else AttackAtCursor(area,cursor);
            }
            ReadDesktopBattlePointer();
        }
        static Rect MiniRect(Rect area)
        {
            area=MobileSafe(area);
            float size=Mathf.Min(136,Mathf.Floor(area.height*.25f));
            return new Rect(area.x+5,area.y+5,size,size);
        }
        void SkillKeyDown(int index,bool learn)
        {
            if(learn)
            {
                DismissDesktopAim(Time.frameCount);
                Order(new BattleOrder{type="learn",i=index});
            }
            else if(!TryUlpianReturn(index))BattleHotkey("skill",index);
        }

        // The legacy catalogue describes Ulpian Q as an endpoint circle.
        // Match.line uses half of reach(4) plus reach(1) on the whole segment.
        static readonly AimShape UlpianQGuide=new AimShape {shape="capsule",range=18,radius=2.7f};
        static AimShape SkillGuide(ContentEntry hero,int index)
        {
            if(hero?.aim==null || (uint)index>=hero.aim.Length)return null;
            var shape=hero.aim[index];
            return hero.id=="ulpian" && index==0 && shape?.shape=="circle" && shape.range==UlpianQGuide.range
                ?UlpianQGuide:shape;
        }

        // Exusiai Q is catalogued as an ammo buff, but starts with a directed dash.
        static readonly AimShape ExusiaiDashGuide=new AimShape {shape="line",range=5};
        static readonly AimShape UlpianThrowGuide=new AimShape {shape="capsule",range=21.6f,radius=3.15f};

        static AimShape VisibleSkillGuide(ContentEntry hero,int index,Unit unit,string team)
        {
            if(hero?.id=="exusiai" && index==0)return ExusiaiDashGuide;
            var guide=SkillGuide(hero,index);
            if(index!=2 || hero?.id!="ulpian" || guide?.shape!="line" ||
                guide.range!=UlpianThrowGuide.range || !UlpianRecast.Allied(unit,team))return guide;
            if(UlpianRecast.Ready(unit,team))return null; // The fixed anchor replaces the cursor.
            return unit.ulpianR==1?UlpianThrowGuide:guide;
        }

        Unit ReturnCaster(int index)
        {
            if(index!=2 || localView?.units==null || !string.IsNullOrEmpty(localView.winner))return null;
            string self=LocalId;
            foreach(var u in localView.units)
                if(u?.id==self && UlpianRecast.Ready(u,options.team))return u;
            return null;
        }

        static BattleOrder ReturnOrder(Unit caster,string team)
        {
            if(!UlpianRecast.Ready(caster,team))return null;
            var p=new Point {x=caster.anchor.x,z=caster.anchor.z};
            return new BattleOrder {type="skill",i=2,slot=2,p=p,x=p.x,z=p.z};
        }

        bool TryUlpianReturn(int index)
        {
            if(index!=2)return false;
            var order=ReturnOrder(ReturnCaster(index),options.team);
            if(order==null)return false;
            aiming=null;
            suppressLeftFrame=Time.frameCount;
            battlefield?.ShowReturnPulse(order.p);
            Order(order);
            return true;
        }

        AimShape CurrentAim(int index)
        {
            if(BattleCatalog?.heroes==null || localView?.units==null)return null;
            string self=LocalId;
            foreach(var unit in localView.units)
            {
                if(unit.id!=self)continue;
                return VisibleSkillGuide(BattleHero(unit.hero),index,unit,options.team);
            }
            return null;
        }

        bool SkillUsesGround(int index)
        {
            switch(CurrentAim(index)?.shape)
            {
                case "line": case "cone": case "circle": case "square": case "capsule":
                case "area": case "point": case "dash": return true;
                default:return false;
            }
        }

        // A tap can wait for one ready frame. Repeats exist only while the key
        // is physically held, so releasing during recovery cannot queue a shot.
        bool pendingCursorAttack, cursorHeld, cursorRepeat, bufferedHeroesOnly;
        bool SustainCursorAttack => cursorHeld && Time.unscaledTime-cursorPressedAt>=.18f;
        float cursorPressedAt;

        void ResetCursorAttack() => bufferedHeroesOnly=pendingCursorAttack=cursorHeld=cursorRepeat=false;

        bool ReadCursorAttack() => PollCursorAttack(Input.GetKeyDown(KeyCode.A),Input.GetKey(KeyCode.A),
            aiming!=null || !MouseScheme || cancelMovement || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.V) ||
            Input.GetKeyDown(KeyCode.B) || dockMenu,Input.GetMouseButtonDown(0),
            Time.unscaledTime);

        bool PollCursorAttack(bool pressed,bool held,bool blocked,bool click,float now)
        {
            if(blocked){ResetCursorAttack();return false;}
            if(pressed || !pendingCursorAttack)bufferedHeroesOnly=false;
            if(pressed)cursorPressedAt=now;
            if(cursorHeld && !held && now-cursorPressedAt>=.18f)pendingCursorAttack=false;
            cursorHeld=held && (pressed || cursorHeld);
            cursorRepeat=!pressed && !pendingCursorAttack && cursorHeld;
            bool requested=pressed || pendingCursorAttack || cursorRepeat;
            pendingCursorAttack=false;
            return !click && requested;
        }

        Unit CursorTarget(Rect area,Vector2 cursor,string self)
        {
            var enemy=battlefield.CursorAttack(area,cursor,self,cursorRepeat,out bool waiting,bufferedHeroesOnly);
            pendingCursorAttack=waiting && !cursorRepeat;
            // Releasing the modifier during cooldown must not turn this tap into a minion attack.
            bufferedHeroesOnly=pendingCursorAttack && (bufferedHeroesOnly || battlefield.HeroesOnly);
            return enemy;
        }

        void AttackNearestInRange(Rect area,Vector2 cursor)
        {
            if(!BattlePointerReady || aiming!=null || dockMenu || !WorldInput(area,cursor) || BattleMini(area).Contains(cursor))return;
            var enemy=CursorTarget(area,cursor,LocalId);
            if(enemy!=null)AttackTarget(enemy,true);
        }

        void AttackAtCursor(Rect area,Vector2 cursor)
        {
            // Hover attacks use the same visible hit boxes and explicit target
            // as a left click. Keep the original auto attack for an empty pick.
            if(WorldInput(area,cursor) && !BattleMini(area).Contains(cursor))
            {
                var enemy=battlefield.PickTarget(area,cursor,options.team,false,true);
                if(enemy!=null){AttackTarget(enemy);return;}
            }
            if(!battlefield.HeroesOnly)AutoAttack();
        }

        void AttackTarget(Unit enemy,bool cursorAttack=false)
        {
            selected=enemy.id;
            bool drag=cursorAttack && pointerDrag==PointerDrag.Move && Input.GetMouseButton(1);
            bool resume=drag || cursorAttack && SustainCursorAttack;
            Order(new BattleOrder{type="attack",action=cursorAttack?"cursorAttack":null,target=enemy.id,
                resumeMove=resume,p=new Point{x=enemy.x,z=enemy.z}});
        }

        void AutoAttack()
        {
            var me=Array.Find(localView.units,u=>u.id==LocalId);
            if(me!=null)Order(new BattleOrder{type="attack",autoAttack199=true,p=new Point{x=me.x,z=me.z}});
        }

        Unit InputCaster()
        {
            if(localView?.units==null)return null;
            string self=LocalId;
            foreach(var u in localView.units)if(u?.id==self)return u;
            return null;
        }

        // A recharge clock may run while the owner still has a charge or a recast.
        // Keep input, previews and both HUDs on the same confirmed match state.
        float CastCooldown(Unit me,string action,int index)
        {
            if(me==null || index<0)return 0;
            if(action=="summon")return Remaining(me.sumCd,index);
            if(action!="skill")return 0;
            if(index==0 && (me.hero=="saria" && me.saria1511?.charges>0 ||
                me.hero=="zuole" && me.zlQCharges>0))return 0;
            if(index==1 && TexasRecast(me,localView,options.team) ||
                index==2 && UlpianRecast.Ready(me,options.team))return 0;
            return Remaining(me.skillCd,index);
        }

        string cooldownTip;
        float cooldownTipUntil;
        bool Aim(string action,int index)
        {
            var me=InputCaster();
            float cd=CastCooldown(me,action,index);
            if(cd>0)
            {
                if(aiming=="skill" || aiming=="summon")aiming=null;
                // An active Logos skill can be turned off during its cooldown.
                if(action=="skill" && me.hero=="logos" && me.logos195?.Active(index)==true)
                {
                    Order(new BattleOrder{type="skill",i=index,slot=index,p=new Point{x=me.x,z=me.z}});
                    return false;
                }
                cooldownTip=(action=="summon"?"召唤师技能":"技能")+$"冷却中    {Mathf.Ceil(cd*10)/10:0.0} 秒";
                cooldownTipUntil=Time.unscaledTime+.8f;
                return false;
            }
            cooldownTipUntil=0;
            CancelPointerDrag();dockMenu=false;aiming=action;slot=index;store=false;
            return true;
        }

        bool DropCoolingAim()
        {
            if((aiming!="skill" && aiming!="summon") || CastCooldown(InputCaster(),aiming,slot)<=0)return false;
            aiming=null;
            return true;
        }
        void Order(BattleOrder order)
        {
            if(order.type!="moveTo" && order.type!="move")
            {
                pendingCursorAttack=false;
                if(order.action!="cursorAttack" || !order.resumeMove)CancelPointerDrag();
                if(order.type=="recall"){ResetTouchAttack();aiming=null;selected=null;dockMenu=false;}
                if(order.type=="recall" || order.type=="attack" && order.action!="cursorAttack")ResetCursorAttack();
            }
            if(order.type=="move" && (order.x!=0 || order.z!=0) || order.autoAttack199)selected=null;
            battlefield?.NoteCommand(order);
            if(room!=null)
            {
                QueueWeb(WebCommandJson(order),order.type);return;
            }
            if(nativeRoom!=null && !nativeRoom.Host)
            {
                int sequence=nativeRoom.SendOrder(order);
                if(sequence>0)
                {
                    battlefield?.PredictOrder(order,sequence);
                    if(order.type=="skill" && CastCooldown(InputCaster(),"skill",order.i)<=0)
                        battlefield?.PreviewSkill(order,sequence);
                }
                return;
            }
            string command=order.CommandJson();
            if(nativeRoom?.Host==true)roomInput=true;
            if(scheduledBattle)orderResults.Enqueue((localMatch.ScheduleOrder(command),order.type,order.i));
            else ShowOrderResult(localMatch.Order(command),order.type,order.i);
        }

        const string RejectedOrder="当前无法执行该操作";
        float orderNoticeUntil;
        string orderReason;
        string RejectionHint(string type,int index)
        {
            if(localView?.units==null)return RejectedOrder;
            string self=LocalId;
            foreach(var me in localView.units)
            {
                if(me.id!=self)continue;
                if(type=="recall")return me.alive?"当前状态无法回城":"阵亡时无法回城";
                if(type=="learn" && me.points<=0)return "没有可用的技能点";
                if(type=="skill")
                {
                    if(me.skillLv!=null && (uint)index<me.skillLv.Length && me.skillLv[index]==0)
                        return "技能尚未学习，请先升级";
                    if(CastCooldown(me,type,index)>0)return "技能冷却中";
                }
                if(type=="summon" && Remaining(me.sumCd,index)>0)return "召唤师技能冷却中";
                break;
            }
            return RejectedOrder;
        }

        void ShowOrderResult(bool accepted,string type,int index)
        {
            // Held movement repeats every 100 ms. It must not erase the reason
            // a skill failed, or replace it with an unrelated movement warning.
            if((type=="move" || type=="moveTo") && notice==RejectedOrder && Time.unscaledTime<orderNoticeUntil)return;
            notice=accepted?"":RejectedOrder;
            if(accepted)return;
            orderReason=RejectionHint(type,index);
            orderNoticeUntil=Time.unscaledTime+2;
        }

        void LocalPoint(Point point, Unit enemy)
        {
            if(DropCoolingAim())return;
            if (aiming != null)
            {
                if(enemy==null && battlefield?.HeroesOnly==true &&
                    (aiming=="skill" && CurrentAim(slot)?.shape=="target" ||
                     aiming=="summon" && options.summons!=null && (uint)slot<options.summons.Length &&
                     (options.summons[slot]=="smite" || options.summons[slot]=="ignite" || options.summons[slot]=="exhaust")))
                {aiming=null;return;}
                if(aiming=="skill" && enemy==null)
                    battlefield?.AlignSkillDirection(point,LocalId,slot,CurrentAim(slot));
                string spell=AimedSummoner;
                if((spell=="ignite" || spell=="exhaust" || spell=="smite") && InputCaster() is Unit caster)
                {
                    enemy=battlefield.SummonerTarget(caster,spell,new Vector2(point.x,point.z),enemy);
                    if(enemy==null)
                    {
                        aiming=null;
                        cooldownTip=spell=="smite"?"请选择范围内的可见野怪":"范围内无有效目标";
                        cooldownTipUntil=Time.unscaledTime+.9f;
                        return;
                    }
                    point.x=enemy.x;point.z=enemy.z;
                }
                point.target=enemy?.id;
                var cmd = new BattleOrder {type=aiming, i=slot, slot=slot, p=point, target=enemy?.id, x=point.x,z=point.z};
                if (aiming=="training176") cmd.action="dummyAdd";
                if(aiming=="releaseR"){cmd.type="skill";cmd.p.release=true;}
                aiming = null;
                Order(cmd);
            }
            else if (enemy != null) AttackTarget(enemy);
            else { selected=null; Order(new BattleOrder {type="moveTo",x=point.x,z=point.z}); }
        }

        void DrawLocal(float width, float height)
        {
            if(releasePanelFocus){GUI.FocusControl(null);releasePanelFocus=false;}
            if(rawMap!=null){DrawWorkshop(width,height);return;}
            if(library || playingReplay!=null){DrawReplay(width,height);return;}
            if(draftView!=null){DrawDraft(height);return;}
            if (localView == null)
            {
                if(nativeRoom?.InternetCode!=null)DrawInternetLobby(width-28,height-24);
                else if (nativeRoom != null) DrawRoom();
                else if (ControlsOpen || NeedsControlSetup) DrawControlSetup(width, height);
                else DrawSelection(width, height);
                return;
            }
            string self=LocalId;
            Unit me=null;
            foreach(var u in localView.units)if(u.id==self){me=u;break;}
            var hero=BattleHero(me?.hero??options.hero);
            bool finished=!string.IsNullOrEmpty(localView.winner);
            PrepareBattleStyles();
            if(TouchInterface && score && !finished)
            {
                DrawTouchScore(TouchLayout(new Rect(0,0,width,height)),me,hero);
                return;
            }
            if(finished || store || score || tactics)DrawBattleHeader(width,height,me,hero,finished);
            if(localView==null)return;
            if(finished || score){DrawScoreboard(width,height);return;}
            if(store || tactics)
            {
                if(store)DrawStore(me,width,height);
                else
                {
                    GUILayout.Space(39);
                    tacticsScroll=GUILayout.BeginScrollView(tacticsScroll,GUILayout.Height(height-65));
                    DrawTactics(me);
                    GUILayout.EndScrollView();
                }
                return;
            }
            var area=new Rect(0,0,width,height);
            var dock=BattleDock(area);
            FitBattleViewport(height);
            Vector2? touchAim=TouchInterface?MobilePreview(area):null;
#if UNITY_STANDALONE_WIN
            if(smokeSkillPointer.HasValue)touchAim=smokeSkillPointer;
#endif
            if(!TouchInterface && Event.current.type==EventType.MouseDown && BuffBounds(dock,me).Contains(Event.current.mousePosition))
                Event.current.Use();
            ConsumePolledBattlePress(area);
            var mini=BattleMini(area);
            if(!TouchInterface && Event.current.type==EventType.MouseDown &&
                MobileBattleLayout.ZoomButton(mini).Contains(Event.current.mousePosition))
            {
                if(Event.current.button==0)largeMini=!largeMini;
                Event.current.Use();
            }
            if(!Application.isMobilePlatform && Event.current.type==EventType.MouseDown && mini.Contains(Event.current.mousePosition))
            {if (Event.current.button <= 1) DesktopMinimapClick(battlefield.MinimapPoint(mini,Event.current.mousePosition));Event.current.Use();}
            DropCoolingAim();
            var guide=aiming=="skill"?VisibleSkillGuide(hero,slot,me,options.team):null;
            bool draggingAttack=TouchInterface && mobileTouches.Attacking && mobileTouches.AttackAiming;
            string locked=draggingAttack?touchFocus:attackLock;
            battlefield.Overlay(area,options.team,LocalId,mobileTouches.Attacking?touchFocus:locked??selected,
                aiming!=null,DesktopBattleClick,guide,DesktopPointerGroundOnly(),dock,mini,touchAim,aiming=="skill"?slot:-1,
                TouchInterface && CancellingTouch(area)?null:AimedSummoner,TouchInterface,
                TouchInterface && ShowAttackGuide?mobileTouches.AttackDrag:(Vector2?)null,PreviewSuggestion());
            battlefield.DrawCommandFeedback(area,mini,aiming!=null,locked);
            DrawMapTools(mini);
            if(TouchInterface)
            {
                DrawMobileControls(area,hero);
                DrawTouchHud(area,me,hero);
            }
            else DrawBattleDock(dock,me,hero);
            if(localView!=null)DrawEliminations(MobileSafe(area));
        }

        void DrawSelection(float width, float height) => DrawDeployment(width, height);

        void OpenRoom(bool host,bool loopbackOnly=false,int loopbackPort=-1,string internetCode=null)
        {
            try
            {
                options.training=false;options.trial=false;
                if(!host)options.unlocked=PlayerPrefs.GetInt("theresisTrial")==1;
                nativeRoom=new NativeRoom(options,BattleCatalog,host,hostAddress.Trim(),TerminalAlias,
                    loopbackOnly:loopbackOnly,loopbackPort:loopbackPort,enableUdp:true,internetCode:internetCode,tryDirect:tryDirect);
                nativeRoom.Received=ReceiveNative;
                WarmRoom(host?options.map:null);
                networkCaption=null;
                if(host)localMatch.PrimeRoom(options);
                else if(Application.isMobilePlatform)nativeRoom.EnableGuestDecoder();
                if(host)nativeRoom.RestoredSeat=id=>
                {
                    localMatch.Reconnect(id);
                    // A finished match has no next tick to refresh a reconnect.
                    if(!string.IsNullOrEmpty(localView?.winner))nativeRoom.Publish(localMatch);
                };
                if(host)nativeRoom.LostSeat=id=>{if(nativeRoom.Playing)localMatch.Disconnect(id);};
                notice="";
            }catch(Exception e){notice=e.Message;}
        }

        void ReceiveNative(RoomMessage m)
        {
            if(m.type=="mapPing")
            {
                if(m.team==options.team && m.order!=null && string.IsNullOrEmpty(localView?.winner))
                    battlefield?.AddMapPing(m.order.i,new Vector2(m.order.x,m.order.z),Time.unscaledTime);
                return;
            }
            if(m.type=="welcome" || m.type=="lobby"){WarmRoom(nativeRoom.Map,m.seats);return;}
            if(m.type=="draft"){SetDraft(m.view);return;}
            if(m.type=="pick"||m.type=="confirm")
            {
                AdvanceDraft(new DraftChoice{player=m.player,pick=m.type=="pick"?m.hero:null,summons=m.type=="confirm"?m.summons:null});
                return;
            }
            if(m.type=="error"){notice=m.error;return;}
            if(m.type=="order")
            {
                if(!string.IsNullOrEmpty(localView?.winner))return;
                roomInput=true;
                if(scheduledBattle)remoteOrders.Enqueue(localMatch.ScheduleRemoteOrder(m.player,m.order,m.orderSequence));
                else localMatch.RemoteOrder(m.player,m.order,m.orderSequence);
                return;
            }
            if(m.type=="start")
            {
                if(draftView!=null)
                {
                    var s=Array.Find(draftView.seats,row=>row.id==LocalId);
                    if(s!=null){options.hero=s.hero;options.summons=s.summons;}
                    draftView=null;
                }
                var map=string.IsNullOrEmpty(m.view)?NetworkProjection.Map(frontRules,m.map):JsonUtility.FromJson<Config>(m.view).map;
                battlefield?.Dispose();media.Reset();localView=null;activeMap=map;
                var prepared=RoomArena(map);
                bool legacy=map.id=="sanctuary-forest-185" && map.unityJungle!=MapData.SanctuaryLayout && !map.GrandSanctuary;
                // Authored arenas supply both terrain and minimap. Only a custom
                // or legacy map needs the CPU raster and texture upload.
                var asset=legacy || string.IsNullOrEmpty(map.id)?null:Resources.Load<GameObject>("Battlefields/"+map.id);
                if(asset!=null && asset.TryGetComponent<ArenaArt>(out _))arena.Clear();
                else arena.Configure(map);
                OpenBattlefield(map,prepared);
                ReleaseRoomArt();
            }
            if(m.type=="snapshot" && battlefield!=null)
            {
                bool initial=localView==null;
                localView=m.decoded??NetworkProjection.Native(m.view);
                battlefield.ConfirmGuestMotion(localView,LocalId,nativeRoom.PingMs);
                battlefield.Sync(localView,options.team,LocalId);
                if(initial)BeginGuestView();else media.Play(localView,LocalId);
                tickDebt=0;
            }
        }

        void DrawRoom()
        {
            GUILayout.Label("Unity LAN   /   TCP + UDP "+NativeRoom.Port+"   "+nativeRoom.Map);
            var seats=nativeRoom.Seats;
            if(nativeRoom.FixedTeams)
            {
                GUILayout.Label("5v5 固定阵容   /   开战时由 AI 补齐空位");
                for(int i=0;i<5;i++)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(ScrimLanes[i],GUILayout.Width(48));
                    for(int k=i;k<10;k+=5)
                    {
                        var seat=Array.Find(seats,s=>s.hero==Scrim.Heroes[k]);
                        string player=seat==null?"AI":seat.name+(seat.ready?" · 已就绪":" · 等待");
                        GUILayout.Label((k<5?"A   ":"E   ")+ScrimLabels[k]+"    "+player,GUILayout.ExpandWidth(true));
                    }
                    GUILayout.EndHorizontal();
                }
            }
            else foreach(var s in seats) GUILayout.Label(s.team+"    "+s.name+"    "+s.hero+"    "+(s.ready?"READY":""));
            if(!string.IsNullOrEmpty(notice))GUILayout.Label(notice);
            if(nativeRoom.Host)
            {
                GUI.enabled=nativeRoom.CanStart;
                if(GUILayout.Button("Start battle"))
                {
                    Deploy();
                }
                GUI.enabled=true;
            }
            else if(GUILayout.Button("Ready"))nativeRoom.Ready();
            if(GUILayout.Button("Leave room")){nativeRoom.Dispose();nativeRoom=null;options.seats=null;}
        }

        void DrawTactics(Unit me)
        {
            if(me==null)return;
            if(me.points>0 && GUILayout.Button("升级被动"))Order(new BattleOrder{type="learn",i=3});
            if(me.hero=="logos" && me.logos195?.canEvolve!=null)
                for(int i=0;i<me.logos195.canEvolve.Length;i++)
                    if(me.logos195.canEvolve[i] && GUILayout.Button("进化 "+SkillKeys[i]))Order(new BattleOrder{type="evolveLogos195",i=i});
            if(me.hero=="amiya")
            {
                GUILayout.BeginHorizontal();
                foreach(var stance in new[]{("术师","caster"),("近卫","guard"),("医疗","medic")})
                    if(GUILayout.Button(stance.Item1))Order(new BattleOrder{type="amiyaShift1512",form=stance.Item2});
                GUILayout.EndHorizontal();
            }
            if(me.hero=="exusiai" && GUILayout.Button("向友方干员部署信标")){tactics=false;Aim("beacon1512",0);}
            if(me.viviana196?.rCharge?.serial>0 && GUILayout.Button("释放蓄力 R")){tactics=false;Aim("releaseR",2);}
            var cost=localView.cost;
            if(cost!=null)
            {
                if(cost.aiEnabled159G!=null)
                {
                    bool old=options.team=="A"?cost.aiEnabled159G.A:cost.aiEnabled159G.E;
                    bool value=GUILayout.Toggle(old,"允许本队 AI 使用费用");
                    if(old!=value)Order(new BattleOrder{type="costAi159G",enabled=value});
                }
                GUILayout.Label("队伍费用  "+(int)(options.team=="A"?cost.A:cost.E));
                GUILayout.BeginHorizontal();
                foreach(int tier in new[]{50,100,200,500})
                    if(GUILayout.Button("增援  "+tier))Order(new BattleOrder{type="cost",tier=tier});
                GUILayout.EndHorizontal();
                var grant=options.team=="A"?cost.harvester171?.A:cost.harvester171?.E;
                if(grant!=null && grant.available && grant.affordable)
                    foreach(var lane in activeMap.lanes)
                        if(GUILayout.Button("部署收割者 · "+lane.id))Order(new BattleOrder{type="buyHarvester",grantId=grant.grantId,lane=lane.id});
            }
            if(options.training && localView.training176?.controls!=null)
            {
                var state=localView.training176.controls;
                GUILayout.BeginHorizontal();
                bool ai=GUILayout.Toggle(state.ai,"干员 AI"),minions=GUILayout.Toggle(state.minions,"兵线"),jungle=GUILayout.Toggle(state.jungle,"野区");
                GUILayout.EndHorizontal();
                if(ai!=state.ai || minions!=state.minions || jungle!=state.jungle)
                    Order(new BattleOrder{type="training176",action="controls",ai=ai,minions=minions,jungle=jungle});
            }
            if(options.training)
                foreach(var action in new[]{("撤销训练操作","undo"),("清除假人","clearDummies"),("刷新冷却","cooldowns"),("返回泉水","fountain"),("重置伤害统计","resetStats"),("刷新野区","respawnJungle")})
                    if(GUILayout.Button(action.Item1))Order(new BattleOrder{type="training176",action=action.Item2});
            if(GUILayout.Button("返回战场"))tactics=false;
        }

    }
}
