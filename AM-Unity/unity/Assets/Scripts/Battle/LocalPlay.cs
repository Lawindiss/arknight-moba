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
        public string cardId,token;
        public int round;
        public bool ai,minions,jungle;
        public string[] items;
        public int i, slot, value,tier;
        public bool enabled;
        public bool autoAttack199, resumeMove;
        public bool kaltsitHeal201,kaltsitPetOrder201;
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
#if UNITY_STANDALONE_WIN
            // A target that died in transit must fail, not fall back to the map origin.
            if(type=="skill" && i==2 && action=="roster52" && !string.IsNullOrEmpty(p?.target))
                return "{\"type\":\"skill\",\"i\":2,\"p\":{\"target\":"+Newtonsoft.Json.JsonConvert.ToString(p.target)+"}}";
#endif
            return JsonUtility.ToJson(this);
        }
    }

    public sealed partial class LanClient
    {
        EmbeddedMatch localMatch;
        Battlefield battlefield;
        MapData activeMap;
        NativeRoom nativeRoom;
        string rejectedRoom;
        string hostAddress="127.0.0.1";
        string LocalId => room!=null?id:nativeRoom?.PlayerId??"local";
        readonly MatchOptions options = new MatchOptions { grandSanctuary=true };
        Snapshot localView;
        double tickDebt;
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
            exitPrompt60=default;
            CancelPointerDrag();
            panelFinger=-1;
            emoteOpen=false;
            if(TouchInterface){EndTouchPan();mobileTouches.Reset(Input.touchCount>0);ResetTouchAttack();}
            dockMenu=false;
            #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            CloseBook127();
            if(ChoosingNearl258)aiming=null;
#endif
            store=panel==BattlePanel.Store && !store;
            bool closingScore=score;
            score=panel==BattlePanel.Score && !score;
            tactics=panel==BattlePanel.Tactics && !tactics;
            if(store || tactics || closingScore || (score && !RosterAim52(InputCaster())))aiming=null;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(practiceUi27?.editing==true){releasePanelFocus=true;practiceUi27.editing=false;}
#endif
            if(storeTextFocused)releasePanelFocus=true;
            storeTextFocused=false;
        }

        void ReadPanelKeys(bool escape,bool scoreboardKey,bool shopKey)
        {
            #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(escape && page127!=null){Back127();return;}
#endif
            if(escape){aiming=null;SwitchPanel(BattlePanel.None);return;}
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(tactics && practiceUi27?.editing==true)return;
#endif
            if(store && storeTextFocused)return;
            if(scoreboardKey)SwitchPanel(BattlePanel.Score);
            else if(shopKey)SwitchPanel(BattlePanel.Store);
        }

        void ResetBattlePanels()
        {
            SwitchPanel(BattlePanel.None);
            emotePendingUntil=0;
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
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        bool axisWindup257E;
#endif
        bool pcBlurred, pcBrake, pcPointBrake;
        int pcSliderRelease, pcHeldArrows;
        bool TakePcBrake(out bool point)
        {
            point=pcPointBrake;
            pcPointBrake=false;
            if(!pcBrake)return false;
            pcBrake=false;
            return true;
        }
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
            RefreshBossAvailability();
        }

        void BeginLocal(bool solo87=false)
        {
            try
            {
                PrepareLocalField(localMatch.BeginWithProfile87(options,solo87));
                CommitLocalView(localMatch.Step(0));
            }
            catch (Exception e) { notice = e.Message; Debug.LogException(e); }
        }

        void PrepareLocalField(MapData map,ArenaArt prepared=null)
        {
            activeMap=map;
            StartRecording();
            PrepareBattleFloor(map);
            OpenBattlefield(map,prepared);
        }

        void PrepareBattleFloor(MapData map)
        {
            // Match the battlefield's legacy-geometry guard on guests as well.
            if(Battlefield.AuthoredArena(map)==null)arena.Configure(map);
            else arena.Clear();
        }

        void OpenBattlefield(MapData map,ArenaArt prepared=null)
        {
            battlefield=new Battlefield(arenaCamera,map,arena.Texture,prepared,room!=null && ReferenceEquals(map,webMap)){SmoothMovement=true,MinimapMedia=media};
#if UNITY_STANDALONE_WIN
            battlefield.BindDuelAim(map,frontRules);
#if !UNITY_EDITOR
            battlefield.offlinePresentation257=room==null && nativeRoom==null && playingReplay==null;
#endif
#endif
            // Input runs before the first HUD repaint. Both must use the same camera.
            FitBattleViewport(Screen.height/InterfaceScale);
        }

        void FitBattleViewport(float height) =>
            battlefield.Viewport(new Rect(0,0,1,1),(DockHeight+DockGap)/Mathf.Max(1,height));

        void CommitLocalView(Snapshot view)
        {
#if UNITY_STANDALONE_WIN
            trialAttempt29=options.trial?view?.trialMatch29:null;
            trialResult29=null;
            ResetReport35();
#endif
            localView=view;
            if (view.roster!=null && Array.Exists(view.roster,seat=>seat?.hero=="patriot"))
            {
                NorthAssets.Warm();
                Battlefield.WarmNorthEffects();
            }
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
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(!battlefield.FinishTrial70(localView,options.team,LocalId))
#endif
                battlefield.Sync(localView,options.team,LocalId);
            ConfigureBattleCamera();
            PrepareMatchAssets();
            tickDebt = 0;
            movement = default;
            notice = "";
            BeginBattleShopping();
        }

        void PrepareMatchAssets()
        {
#if UNITY_STANDALONE_WIN
            // Also prime guests and direct joins without a deployment screen.
            // Existing requests are shared with the deployment queue.
            if(!TouchInterface && InputCaster() is Unit seat)
                media.QueueDockIcons(null,seat.hero,options.summons,localView.roster);
#endif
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
#if UNITY_STANDALONE_WIN
            // This unit can appear without its owner being visible. Prime only
            // art from the public lineup, never the summon or its position.
            if(localView?.roster!=null && Array.Exists(localView.roster,u=>u?.hero=="eyja"))
                yield return "Units/costStar";
#endif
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
            #if UNITY_STANDALONE_WIN
            // Bound work per frame and keep requests local to this match.
            if(field!=battlefield || media.BattleLevel<=0)yield break;
            const int batch=4;
            var paths=new string[batch];
            var pending=new ResourceRequest[batch];
            using(var clips=media.MatchClips(roster).GetEnumerator())
            {
                while(field==battlefield && media.BattleLevel>0)
                {
                    int n=0,started=Time.frameCount;
                    while(n<batch && clips.MoveNext())
                    {
                        paths[n]=clips.Current;
                        pending[n]=Resources.LoadAsync<AudioClip>(paths[n]);
                        ++n;
                    }
                    for(int i=0;i<n;i++)
                    {
                        var request=pending[i];
                        if(!request.isDone)yield return request;
                        if(field!=battlefield || media.BattleLevel<=0)yield break;
                        media.PrepareClip(paths[i],request.asset as AudioClip);
                    }
                    if(n<batch)yield break;
                    if(Time.frameCount==started)yield return null;
                }
            }
            #else
            foreach(string path in media.MatchClips(roster))
            {
                if(field!=battlefield)yield break;
                var request=Resources.LoadAsync<AudioClip>(path);
                yield return request;
                if(field!=battlefield)yield break;
                media.PrepareClip(path,request.asset as AudioClip);
            }
            #endif
        }

        void CloseLocal()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(practiceUi27?.editing==true)releasePanelFocus=true;
            practiceUi27=null;
#endif
            companion26=default;
            StopDraftSound21B();
            ResetHexState();
            if(options!=null)options.hexMode=false;
            CancelDeployment();
            keepPlan59=false;
            scheduledBattle=false;
            afterScheduledStep=null;
            remoteOrders.Clear();
            pendingStep=null;
            orderResults.Clear();
            CloseRulesDuel();
            rulesTraining?.Dispose();
            rulesTraining = null;
            FinishRecording();media?.Reset();playingReplay=null;library=false;webSetup=false;
            mobileTouches.Reset();movement=default;cancelMovement=pcBrake=pcPointBrake=false;touchWindup=false;
            draftView=null;
            rawMap=null;grabbed=null;
            nativeRoom?.Dispose();nativeRoom=null;options.seats=null;
            ResetLobby();
#if UNITY_STANDALONE_WIN
            EndCrystal257();
#endif
            battlefield?.Dispose();battlefield=null;
            if (frontCatalog != null && localMatch?.Catalog != null)
            {
                frontCatalog.maps = localMatch.Catalog.maps;
                var trialHero = Array.Find(frontCatalog.heroes, h => h.id == "theresis");
                if (trialHero != null) trialHero.unavailable = !CanPickTheresis;
                var duke = Array.Find(frontCatalog.heroes, h => h.id == "duke234");
                if (duke != null) duke.unavailable = !CanPickDuke;
            }
#if UNITY_STANDALONE_WIN
            trialAttempt29=trialResult29=null;
            EndTrial35();
#endif
            localMatch?.Dispose(); localMatch = null; localView = null;
            ResetBattlePanels();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            ResetNearl258();
#endif
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            frameWindow=default;
#endif
            aiming = null; selected = null; notice = "";
            arena.Clear();
        }

        void LateUpdate()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            SampleMobileBattle();
#endif
#if UNITY_STANDALONE_WIN
            openingTrace?.Mark("lateBegin");
            if(stallTrace!=null)stallTrace.lateStart=StallTrace.Clock;
#endif
            battlefield?.AnimateOperators(playingReplay!=null?(float?)replayTime:null);
#if UNITY_STANDALONE_WIN
            if(finale257!=null)AdvanceCrystal257();
            if(report35!=null)AdvanceReport35();
#endif
            UpdateEnemyHover();
#if UNITY_STANDALONE_WIN
            if(stallTrace!=null)stallTrace.lateEnd=StallTrace.Clock;
            openingTrace?.Mark("lateEnd");
#endif
        }

        void ApplyLiveFrame(Snapshot view,int steps=1)
        {
            // Non-threaded platforms also publish every completed 50 ms tick.
            if(!scheduledBattle && nativeRoom?.Host==true)nativeRoom.Publish(localMatch);
#if UNITY_STANDALONE_WIN
            if(stallTrace!=null)stallTrace.syncStart=StallTrace.Clock;
#endif
#if UNITY_STANDALONE_WIN
            bool lastHit257=!string.IsNullOrEmpty(view?.winner) && localView!=null &&
                string.IsNullOrEmpty(localView.winner);
#endif
            localView=view;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            battlefield.SyncProjected57(view,options.team,LocalId,null,room==null && nativeRoom==null && playingReplay==null);
#else
            battlefield.Sync(view,options.team,LocalId);
#endif
#if UNITY_STANDALONE_WIN
            if(stallTrace!=null)stallTrace.syncEnd=StallTrace.Clock;
#endif
#if UNITY_STANDALONE_WIN
            media.Play(view,LocalId,room==null && nativeRoom==null && playingReplay==null);
#else
            media.Play(view,LocalId);
#endif
#if UNITY_STANDALONE_WIN
            if(stallTrace!=null)stallTrace.mediaEnd=StallTrace.Clock;
#endif
            if(!scheduledBattle && recording!=null)WriteReplayPart(steps);
#if UNITY_STANDALONE_WIN
            RecordTrial29(view);
            if(lastHit257 && options.trial)CaptureReport35(view);
#if !UNITY_EDITOR
            if(lastHit257 && report35==null)
            {
                try{CaptureMatch259(view);}
                catch(Exception e){Debug.LogWarning("PC259 retaining standard scoreboard: "+e.Message);ResetMatch259();}
            }
#endif
            if(lastHit257)
            {
                battlefield?.CancelMapPing();
                StartCrystal257(view);
            }
#else
            var result=view.theresisTrial?.completion;
            if(options.trial && !options.dukeTrial && result?.winner=="A" && PlayerPrefs.GetInt("theresisTrial")!=1 && result.source=="baseDeath" && result.baseId=="baseE" && result.playerId=="local")
            { PlayerPrefs.SetInt("theresisTrial",1);PlayerPrefs.Save(); }
            if(options.trial && options.dukeTrial && view.dukeCompleted234 && view.winner=="A" && PlayerPrefs.GetInt("dukeTrial234")!=1)
            { PlayerPrefs.SetInt("dukeTrial234",1);PlayerPrefs.Save(); }
#endif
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
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // A solo pre-step precedes external input, so its first published frame
            // gets the same one-tick limit, including frames blocked on VM warm-up.
            if(scheduledBattle && nativeRoom==null && localView.time==.001f)opening=true;
#endif
            if(opening && pendingStep!=null)return;
            tickDebt=Math.Min(tickDebt+Time.unscaledDeltaTime,opening ? .05 : .25);
            if(pendingStep!=null)return;
            int steps=Math.Min(movement.ReleasePending ? 1 : 5,(int)Math.Floor((tickDebt+.000001)/.05));
            if(steps<1)return;
            tickDebt-=steps*.05;
            if(scheduledBattle)pendingStep=localMatch.ScheduleStep(steps,afterScheduledStep);
            else ApplyLiveFrame(localMatch.Step(steps),steps);
            if(movement.AfterTick())Order(new BattleOrder{type="move"});
        }

        void OnApplicationFocus(bool focused)
        {
            if(!focused)exitPrompt60=default;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            frameWindow=default;
#endif
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            pcBlurred=!focused;
            if(!focused)
            {
                // Keep a stop for the next input pump, even on a same-frame switch back.
                // A cancellation on that frame would also discard the first fresh click.
                pcPointBrake |= pointerDrag==PointerDrag.Move;
                pcBrake |= movement.Read(Vector2.zero,Time.unscaledTime,true,true) || pcPointBrake;
                pcHeldArrows=255;
                aiming=null;previewMode=PreviewAim.None;duelAimedSlot=-1;
                EndKeyEdit();
                if(draggingLevel19A!=0){pcSliderRelease=draggingLevel19A;draggingLevel19A=0;}
            }
#endif
            if(!focused)
            {
                battlefield?.CancelMapPing();
                StopDraftSound21B();
                companion26=default;
                cancelMovement=!pcBlurred;ResetCursorAttack();CancelPointerDrag();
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
            SyncDraftSound21B();
#if UNITY_STANDALONE_WIN
            openingTrace?.Sample();
            if(stallTrace!=null)stallTrace.BeginUpdate();
#endif
            if(mobileGate.Paused)return;
            if(battlefield!=null)
                battlefield.HeroesOnly=!Application.isMobilePlatform && Application.isFocused && Input.GetKey(KeyCode.BackQuote);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(!pcBlurred && Input.GetKeyDown(KeyCode.F11))ToggleFullscreen();
#endif
#if UNITY_EDITOR_WIN
            // Entering Play from the background can leave Game view focused
            // even while another application owns the desktop.
            bool foreground=UnityEditorInternal.InternalEditorUtility.isApplicationActive;
            UpdateEditorFrameRate(Application.isFocused, foreground);
            if(!foreground && battlefield!=null)cancelMovement=true;
#endif
            if (deployment!=null) return;
#if UNITY_STANDALONE_WIN
            if(selecting35)return;
#endif
            if (rulesTraining != null)
            {
                UpdateRulesTraining();
                return;
            }
            if(playingReplay!=null)
            {
                if(ReplayKey54(skillKeyPressed))return;
                if(!pausedReplay && replayTime<replayInfo.duration)
                    try{Seek(replayTime+Time.unscaledDeltaTime*ReplaySpeeds[replaySpeed],true);}catch(Exception e){CloseLocal();notice=e.Message;}
                return;
            }
            if(nativeRoom!=null)
            {
                try
                {
                    nativeRoom.Pump();
                    if(rejectedRoom!=null){var error=rejectedRoom;rejectedRoom=null;CloseLocal();notice=error;return;}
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
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            frameWindow.Observe(Time.realtimeSinceStartupAsDouble,Application.isFocused,!TouchInterface && ShowFrameHud);
#endif
            bool localTicks=room==null && (nativeRoom==null || nativeRoom.Host);
            try
            {
                if(localTicks)
                {
                    CollectLiveFrame();
                    if(!string.IsNullOrEmpty(localView.winner))return;
                }
                CheckShopPlan59();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                ObserveNearl258();
#endif
                ReadBattleControls(localTicks);
                NorthFollowCursor();
                if(localTicks)AdvanceLiveMatch();
            }
            catch (Exception e) { CloseLocal(); notice = e.Message; Debug.LogException(e); }
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        bool DefeatedSeat257E(Unit me) => !TouchInterface && rulesTraining==null && playingReplay==null &&
            me!=null && me.kind=="hero" && !me.alive;

        void ClearDeathInput257E()
        {
            // A held key that started on the death screen is not a fresh press.
            // DirectionHeld already re-arms individual keys on release or key-down.
            pcHeldArrows=255;
            pcBrake=pcPointBrake=false;
            ResetCursorAttack();
            CancelPointerDrag();
            selected=null;
            desktopSuggestion=null;
            companion26=default;
            if(aiming!="training176")aiming=null;
            if(movement.Read(Vector2.zero,Time.unscaledTime,true,true))
                Order(new BattleOrder{type="move"});
        }
#endif

        void ReadBattleControls(bool localTicks)
        {
#if UNITY_STANDALONE_WIN
            if(soakActive)return;
#elif UNITY_ANDROID && !UNITY_EDITOR
            if(androidPairLog!=null)return;
#endif
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            bool defeated257E=DefeatedSeat257E(InputCaster());
            if(defeated257E)ClearDeathInput257E();
#endif
            if(TakePcBrake(out bool point))
            {
                // A zero axis intentionally preserves click-to-move in the match core.
                // Retarget only a captured ground drag, never an ordinary released click.
                var self=point?InputCaster():null;
                Order(self!=null && self.alive ? new BattleOrder{type="moveTo",action=room==null?"stopDrag24":null,x=self.x,z=self.z}
                    : new BattleOrder{type="move"});
            }
            if(pcBlurred)return;
            bool overlay = !TouchInterface && (dockMenu || emoteOpen || ControlsOpen || settingsPage19A || frontTransition || draftView!=null);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(ChoosingNearl258)
            {
                ReadBattleCamera(true);
                if(movement.Read(Vector2.zero,Time.unscaledTime,localTicks,true))Order(new BattleOrder{type="move"});
                ReadNearl258(overlay || cancelMovement,skillKeyPressed);
                cancelMovement=false;
                return;
            }
#endif
            if(!overlay && ReadHexKeys())
            {
                companion26=default;
                if(movement.Read(Vector2.zero,Time.unscaledTime,localTicks,true))
                    Order(new BattleOrder{type="move",x=0,z=0});
                return;
            }
            DropCoolingAim();
            bool escape=Input.GetKeyDown(KeyCode.Escape);
            bool panelOpen=store || tactics || score || storeTextFocused;
            bool scoreKey=Input.GetKeyDown(KeyCode.Tab),shopKey=Input.GetKeyDown(MouseScheme ? KeyCode.P : KeyCode.B);
            CancelRecall53(escape,overlay,panelOpen);
            if((!overlay || escape) && !ToggleTactics53(overlay,escape,scoreKey || shopKey,skillKeyPressed))
                ReadPanelKeys(escape,scoreKey,shopKey);
            bool panelTap=false;
            if(Application.isMobilePlatform && !store && !tactics && !cancelMovement && !mobileGate.Blocked && !escape)
                panelTap=ReadBattleTouches();
            else panelFinger=-1;
            bool blocked=(overlay && !dockMenu && !emoteOpen) || panelOpen || store || tactics || score || cancelMovement || mobileGate.Blocked || panelTap ||
                (Application.isMobilePlatform && (dockMenu || escape));
            ReadBattleCamera(blocked || escape);
            if(cancelMovement)DismissDesktopAim(Time.frameCount);
            cancelMovement=false;
            if(blocked){CancelPointerDrag();mobileTouches.Reset(Application.isMobilePlatform && Input.touchCount>0);}
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // Camera, shop, map pings, training tools and level-up stay available.
            if(defeated257E)
            {
                if(!blocked && !overlay && !escape && !BlocksHotkeys22 &&
                    (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)))
                    ReadSkillBindings(true,skillKeyPressed);
                if(!blocked && !overlay && !escape && aiming=="training176")ReadDesktopBattlePointer();
                return;
            }
#endif
            Vector2 dir=blocked ? Vector2.zero : Vector2.ClampMagnitude(mobileTouches.Move + KeyboardDirection(), 1);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // As on touch, refresh only the physical direction still held when
            // the confirmed swing ends. A released or reversed axis never replays.
            bool winding257E=!blocked && !TouchInterface && !MouseScheme && dir!=Vector2.zero &&
                InputCaster()?.attack188?.phase=="windup";
            if(axisWindup257E && !winding257E && !blocked && !TouchInterface && !MouseScheme && dir!=Vector2.zero)
                movement.RefreshHeldDirection();
            axisWindup257E=winding257E;
#endif
            if(movement.Read(dir,Time.unscaledTime,localTicks,blocked))
                Order(new BattleOrder{type="move",x=dir.x,z=dir.y});
            if(battlefield.ChoosingMapPing || pingInputFrame==Time.frameCount)return;
            if(!blocked && !TouchInterface && Input.GetKeyDown(KeyCode.M))largeMini=!largeMini;
            if(blocked || overlay || escape || BlocksHotkeys22)companion26=default;
            if (blocked || CancelDesktopInput(escape)) { ResetCursorAttack(); return; }
            bool learn=Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            if(DispatchPcKeys(learn,skillKeyPressed))return;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(ChoosingNearl258)return;
#endif
            bool cursorAttack=ReadCursorAttack();
            if(!overlay && aiming==null && (cursorAttack || Input.GetKeyDown(KeyCode.V)) && suppressLeftFrame!=Time.frameCount && !Input.GetMouseButtonDown(0))
            {
                var area=DesktopBattleArea(out var cursor);
                if(!CompanionAttackKey26(area,cursor))
                {
                    if(cursorAttack)AttackNearestInRange(area,cursor);
                    else AttackAtCursor(area,cursor);
                }
            }
            ReadDesktopBattlePointer();
        }
        static Rect MiniRect(Rect area)
        {
            area=MobileSafe(area);
            float size=Mathf.Min(136,Mathf.Floor(area.height*.25f));
            return new Rect(area.x+5,area.y+5,size,size);
        }
        static readonly Func<KeyCode,bool> skillKeyPressed=Input.GetKeyDown;
        Action<Point,Unit> desktopClickHandler;
        void ReadSkillBindings(bool learn,Func<KeyCode,bool> pressed)
        {
            var id=InputCaster()?.hero;
            var layout=LayoutKeys(id,MouseScheme);
            for(int i=0,n=FourthSkill.Count(id);i<n;i++)
            {
                int bindingSlot=FourthSkill.DisplaySlot(id,i);
                if(pressed(PcCode(layout[bindingSlot])) ||
                    (bindingSlot==2 && id=="patriot" && pressed(KeyCode.R) && NorthAlias(InputCaster())))
                    SkillKeyDown(bindingSlot,learn);
            }
        }
        void SkillKeyDown(int index,bool learn)
        {
            if(index==FourthSkill.Slot && learn)
            {
                cooldownTip=(FourthSkill.Name(InputCaster()?.hero)??"第四技能")+"随等级自动升级，无需技能点";
                cooldownTipUntil=Time.unscaledTime+1.2f;
                return;
            }
            if(learn)
            {
                DismissDesktopAim(Time.frameCount);
                var unit=InputCaster();
                if(!CanRank123(unit,index))
                {
                    UtilityTip53(unit.points<=0?"没有可用的技能点":RankHint123(unit)??"该技能已满级或尚未达到升级等级");
                    return;
                }
                UiSound(UiCue.Select);
                Order(new BattleOrder{type="learn",i=index});
            }
            else if(!TryUlpianReturn(index))BattleHotkey("skill",index);
        }

        // The legacy catalogue describes Ulpian Q as an endpoint circle.
        // Match.line uses half of reach(4) plus reach(1) on the whole segment.
        static readonly AimShape UlpianQGuide=new AimShape {shape="capsule",range=18,radius=2.7f};
        static AimShape SkillGuide(ContentEntry hero,int index)
        {
            if(index==FourthSkill.Slot)return FourthSkill.Guide(hero?.id);
            if(hero?.aim==null || (uint)index>=hero.aim.Length)return null;
            var shape=hero.aim[index];
            return hero.id=="ulpian" && index==0 && shape?.shape=="circle" && shape.range==UlpianQGuide.range
                ?UlpianQGuide:shape;
        }

        // Exusiai Q is catalogued as an ammo buff, but starts with a directed dash.
        #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        static readonly AimShape SpringLine125=new AimShape {shape="line",range=18,radius=2.1f};
#endif
        static readonly AimShape TalulahGuard=new AimShape {shape="self"};
        static readonly AimShape TalulahSlash=new AimShape {shape="cone",range=9,angle=100};
        static readonly AimShape ExusiaiDashGuide=new AimShape {shape="line",range=5};
        static readonly AimShape UlpianThrowGuide=new AimShape {shape="capsule",range=21.6f,radius=3.15f};

        #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        static readonly AimShape Echo126=new AimShape { shape="line", range=16, radius=1.9f };
#endif
        static AimShape VisibleSkillGuide(ContentEntry hero,int index,Unit unit,string team)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(hero?.id=="patriot")return NorthGuide(index,unit);
            if(index==0 && unit?.dioReach126==16 && hero?.id=="dionysus")return Echo126;
#endif
            #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(hero?.id=="eyja" && index==2 && unit?.spring125!=null)
                return unit.spring125.phase==2?TalulahGuard:SpringLine125;
#endif
            if(hero?.id=="talulah" && index==1)return FourthSkill.ShieldSlash(unit)?TalulahSlash:TalulahGuard;
            if(hero?.id=="exusiai" && index==0)return ExusiaiDashGuide;
            if(index==2 && SunCharge2513.Ready(unit))return SunCharge2513.Guide;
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
            #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(PointPatient128(area,cursor,false))return;
#endif
            var enemy=CursorTarget(area,cursor,LocalId);
            if(enemy!=null)AttackTarget(enemy,true);
        }

        void AttackAtCursor(Rect area,Vector2 cursor)
        {
            // Hover attacks use the same visible hit boxes and explicit target
            // as a left click. Keep the original auto attack for an empty pick.
            if(WorldInput(area,cursor) && !BattleMini(area).Contains(cursor))
            {
                #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if(PointPatient128(area,cursor,false))return;
#endif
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
            // The recast is free. Never rewrite the running first-cast cooldown.
            if(index==2 && SunCharge2513.Ready(me))return 0;
            if(SunCharge2513.Blocked(me,index))
                return Math.Max(Remaining(me.skillCd,index),Math.Max(me.nearlLock2513,me.nearlDash2513));
#if UNITY_STANDALONE_WIN
            if(index==2 && me.hero=="nearl2")
                return Math.Max(me.NearlWait52,Remaining(me.skillCd,index));
            if(!TouchInterface && me.skill28!=null && me.skill28.TryDelay(index,out float delay))return delay;
#endif
            if(index==FourthSkill.Slot)return FourthSkill.Cooldown(me);
            if(index==1 && FourthSkill.ShieldSlash(me))return 0;
            if(index==2 && CrownFogRecast21B(me))return 0;
            if(index==1 && me.HasBloodInfo && me.duke234.charges>0)return 0;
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
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(action!="training176" && DefeatedSeat257E(me)){aiming=null;return false;}
#endif
            if(action=="skill" && me?.hero=="talulah" && (uint)index<3 &&
                (me.skillLv==null || index>=me.skillLv.Length || me.skillLv[index]<=0))
            {
                aiming=null;
                cooldownTip=FourthSkill.TalulahName(index)+"尚未学习";
                cooldownTipUntil=Time.unscaledTime+1;
                return false;
            }
            if(action=="skill" && SunCharge2513.Blocked(me,index))
            {
                aiming=null;
                cooldownTip=ChargeHint2513(me);
                cooldownTipUntil=Time.unscaledTime+Math.Max(me.nearlLock2513,me.nearlDash2513);
                return false;
            }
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
#if UNITY_STANDALONE_WIN
                if(!TouchInterface && action=="skill" && index==2 && me?.NearlWait52>0)
                {
                    cooldownTipUntil=0;
                    return false;
                }
#endif
                cooldownTip=(action=="summon"?"召唤师技能":"技能")+$"冷却中    {Mathf.Ceil(cd*10)/10:0.0} 秒";
                cooldownTipUntil=Time.unscaledTime+.8f;
                return false;
            }
            cooldownTipUntil=0;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if((action=="skill" || action=="summon") && HeldDrag257E)dragGate257E=DragGate257E.Aim;
            else
#endif
                CancelPointerDrag();
            armedCharge2513=action=="skill" && index==2 && SunCharge2513.Ready(me);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(armedCharge2513)nearlCount258=0;
#endif
            dockMenu=false;aiming=action;slot=index;store=false;
            return true;
        }

        bool DropCoolingAim()
        {
            if(aiming!="skill" && aiming!="summon")return false;
            var me=InputCaster();
            bool changed=aiming=="skill" && slot==2 && me?.hero=="nearl2" && armedCharge2513!=SunCharge2513.Ready(me);
            if(!changed && CastCooldown(me,aiming,slot)<=0)return false;
            aiming=null;
            return true;
        }
        void Order(BattleOrder order)
        {
            if(order.type=="attack" && SunCharge2513.Blocked(InputCaster(),0))
            {
                ResetCursorAttack();
                return;
            }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // IMGUI can still run after the polling path on a death frame.
            if((order.type=="attack" || order.type=="moveTo" || order.type=="skill" || order.type=="summon" ||
                order.type=="heal" || order.type=="recall" || order.type=="item160" ||
                order.type=="move" && (order.x!=0 || order.z!=0)) && DefeatedSeat257E(InputCaster()))
            { aiming=null;return; }
            if((order.type=="attack" || order.type=="skill" || order.type=="summon" || order.type=="heal" ||
                order.type=="recall" || order.type=="item160" || order.type=="hexCast206" || order.type=="hexActive206")
                && InputCaster()?.Rider125==true)
            {
                aiming=null;
                pendingCursorAttack=false;
                ResetCursorAttack();
                cooldownTip="骑乘中 · 仅可移动，火山自动索敌";
                cooldownTipUntil=Time.unscaledTime+.72f;
                return;
            }
#endif
            if(order.type!="moveTo" && order.type!="move" && order.type!="emote001" && order.type!="northAim")
            {
                pendingCursorAttack=false;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if(!HoldAfterOrder257E(order))
#endif
                    if(order.action!="cursorAttack" || !order.resumeMove)CancelPointerDrag();
                if(order.type=="recall"){companion26=default;ResetTouchAttack();aiming=null;selected=null;dockMenu=false;}
                if(order.type=="recall" || order.type=="attack" && order.action!="cursorAttack")ResetCursorAttack();
            }
            if(order.type=="move" && (order.x!=0 || order.z!=0) || order.autoAttack199)selected=null;
            battlefield?.NoteCommand(order);
            if(room!=null)
            {
                var body=WebCommandJson(order);
                if(ReferenceEquals(edit59?.order,order))
                    body=edit59.web=new string(body.ToCharArray()); // unique even for identical reset commands
                QueueWeb(body,order.type);return;
            }
            if(nativeRoom!=null && !nativeRoom.Host){nativeRoom.Order(order);return;}
            string command=order.CommandJson();
            int resultSlot=ReferenceEquals(edit59?.order,order)?edit59.ticket:order.i;
            if(scheduledBattle)orderResults.Enqueue((localMatch.ScheduleOrder(command),order.type,resultSlot));
            else ShowOrderResult(localMatch.Order(command),order.type,resultSlot);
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
                if(type=="item160" && PcItems30)return "装备使用失败，请检查冷却、状态和目标";
                if(type=="recall")return me.alive?"当前状态无法回城":"阵亡时无法回城";
                if(type=="learn" && me.points<=0)return "没有可用的技能点";
                if(type=="skill" || type=="talulahExtra")
                {
                    if(index==FourthSkill.Slot && FourthSkill.Cooldown(me)>0)return "技能冷却中";
                    if(index!=FourthSkill.Slot && me.skillLv!=null && (uint)index<me.skillLv.Length && me.skillLv[index]==0)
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
            if(type=="northAim") return;
            if(type=="customBuild171")PlanAnswer59(index,accepted);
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
                if(aiming==Beacon53 && PcBattle53){CommitBeacon53(enemy);return;}
                if(aiming==HexCast){CommitHexTarget(point);return;}
                if(aiming=="item160" && PcItems30){CommitItem30(point,enemy?.id);return;}
                if(enemy==null && battlefield?.HeroesOnly==true &&
                    (aiming=="skill" && CurrentAim(slot)?.shape=="target" ||
                     aiming=="summon" && options.summons!=null && (uint)slot<options.summons.Length &&
                     (options.summons[slot]=="smite" || options.summons[slot]=="ignite" || options.summons[slot]=="exhaust")))
                {aiming=null;return;}
                if(aiming=="skill" && enemy==null)
                    battlefield?.AlignSkillDirection(point,LocalId,slot,CurrentAim(slot));
                if(aiming=="skill" && slot==FourthSkill.Slot)
                {
                    var self=InputCaster();
                    var extra=FourthSkill.Order(self,point,enemy??battlefield?.FourthTarget(self,point));
                    aiming=null;
                    if(extra!=null)Order(extra);
                    else
                    {
                        cooldownTip=self?.hero=="talulah"?"请选择范围内其他友方干员或可见敌人":"请选择范围内可见敌人";
                        cooldownTipUntil=Time.unscaledTime+1;
                    }
                    return;
                }
                string spell=AimedSummoner;
                if((spell=="ignite" || spell=="exhaust" || spell=="smite") && InputCaster() is Unit caster)
                {
                    enemy=battlefield.SummonerTarget(caster,spell,new Vector2(point.x,point.z),enemy);
                    if(enemy==null)
                    {
                        aiming=null;
                        cooldownTip=spell=="smite"?"请选择范围内的可见野怪":spell=="ignite"?"范围内无可见敌方干员":"范围内无有效目标";
                        cooldownTipUntil=Time.unscaledTime+.9f;
                        return;
                    }
                    point.x=enemy.x;point.z=enemy.z;
                }
                // A suggested visible actor supplies a bearing, never a lock-on.
                if(aiming=="skill" && slot==2 && armedCharge2513){enemy=null;point.release=true;}
                point.target=enemy?.id;
                var cmd = new BattleOrder {type=aiming, i=slot, slot=slot, p=point, target=enemy?.id, x=point.x,z=point.z};
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                if(aiming=="training176" && PracticePanelVisible27 && localView.practice27?.enabled==true)
                {
                    aiming=null;
                    PracticePlace27(point);
                    return;
                }
#endif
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
                if(nativeRoom!=null)DrawRoomScreen(width,height);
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
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(options.training)PracticeSync27(me);
#endif
            if(finished || store || score || tactics)DrawBattleHeader(width,height,me,hero,finished);
            if(localView==null)return;
            #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(page127!=null)
            {
                if(ActiveBook127 && (openedScore127?(finished||score):(store&&!finished)))
                { DrawBook127(width,height);return; }
                CloseBook127();
            }
#endif
            if(finished || score){DrawScoreboard(width,height);return;}
            if(store || tactics)
            {
                if(store)DrawStore(me,width,height);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                else if(!TouchInterface && width>=640 && height>=280)DrawPrtsTactics(me,width,height);
#endif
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
            // Snapshot the GUI-space pointer before updating the camera viewport and painting auxiliary overlays.
            var aimPointer=Event.current.mousePosition;
            var dock=BattleDock(area);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            dockPointer127=Event.current.mousePosition;
            NearlMouse258(dock,me);
#endif
            bool hexUI=localView.hexMode && me?.hex254!=null && !Application.isMobilePlatform && !TouchInterface;
            if(hexUI && (hexPanel || (Event.current.isMouse && HexTop(area).Contains(Event.current.mousePosition))))
            { DrawHex254(area,me);return; }
            FitBattleViewport(height);
            Vector2? touchAim=TouchInterface?MobilePreview(area):null;
#if UNITY_STANDALONE_WIN
            if(smokeSkillPointer.HasValue)touchAim=smokeSkillPointer;
#endif
            if(!TouchInterface && Event.current.type==EventType.MouseDown && BuffBounds(dock,me,AmmoHidden).Contains(Event.current.mousePosition))
                Event.current.Use();
            var mini=BattleMini(area);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(Event.current.type==EventType.MouseDown &&
                PressWaves(ReinforcementBounds(mini,dock),Event.current.mousePosition,Event.current.button))
            { Event.current.Use();return; }
            if(!TouchInterface && Event.current.type==EventType.MouseDown &&
                PressEmote(mini,me,Event.current.mousePosition,Event.current.button))
            { Event.current.Use();return; }
#endif
            ConsumePolledBattlePress(area);
            if(!TouchInterface && Event.current.type==EventType.MouseDown &&
                MobileBattleLayout.ZoomButton(mini).Contains(Event.current.mousePosition))
            {
                if(Event.current.button==0)largeMini=!largeMini;
                Event.current.Use();
            }
            if(!Application.isMobilePlatform && Event.current.type==EventType.MouseDown && mini.Contains(Event.current.mousePosition))
            {if (Event.current.button <= 1) DesktopMinimapClick(battlefield.MinimapPoint(mini,Event.current.mousePosition));Event.current.Use();}
            DropCoolingAim();
            bool worldAim=aiming!=null;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(ChoosingNearl258)worldAim=false;
#endif
            var guide=worldAim && aiming=="skill"?VisibleSkillGuide(hero,slot,me,options.team):aiming==HexCast?HexGuide():null;
            bool draggingAttack=TouchInterface && mobileTouches.Attacking && mobileTouches.AttackAiming;
            string locked=draggingAttack?touchFocus:attackLock;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            ReserveEliminations29(MobileSafe(area));
            battlefield.FrameReadout=!TouchInterface && ShowFrameHud ? FrameHudBounds(mini,dock,battlefield.HasPitClockRow):default;
            Rect practiceBounds=options.training?PracticeBounds27(mini,dock):default;
            if(practiceBounds.width>0)
            {
                var frame=battlefield.FrameReadout;
                battlefield.FrameReadout=frame.width<=0?practiceBounds:Rect.MinMaxRect(
                    Mathf.Min(practiceBounds.x,frame.x),Mathf.Min(practiceBounds.y,frame.y),
                    Mathf.Max(practiceBounds.xMax,frame.xMax),Mathf.Max(practiceBounds.yMax,frame.yMax));
            }
            if(Event.current.type==EventType.Repaint && PcBattle53 && !BlocksHotkeys22 &&
               playingReplay==null && me!=null && !battlefield.Overview)
                battlefield.DrawBuildingRanges78(area,me,dock,mini);
#endif
            battlefield.HideAmmo=AmmoHidden;
            battlefield.AmmoArea=TouchInterface?default:AmmoBounds(dock,me);
            battlefield.Overlay(area,options.team,LocalId,mobileTouches.Attacking?touchFocus:locked??selected,
                worldAim,desktopClickHandler??=DesktopBattleClick,guide,DesktopPointerGroundOnly(),dock,mini,touchAim,worldAim && aiming=="skill"?slot:-1,
                TouchInterface && CancellingTouch(area)?null:AimedSummoner,TouchInterface,
                TouchInterface && ShowAttackGuide?mobileTouches.AttackDrag:(Vector2?)null,PreviewSuggestion(),AimingWardP0?itemAim30.active:null,aimPointer);
            if(companion26.pressing)DrawCompanionAim26(area,me);
            battlefield.DrawCommandFeedback(area,mini,worldAim,locked);
            DrawMapTools(mini);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            dockHover127=null;
#endif
            if(TouchInterface)
            {
                DrawMobileControls(area,hero);
                DrawTouchHud(area,me,hero);
            }
            else DrawBattleDock(dock,me,hero);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(localView!=null)
            {
                if(practiceBounds.width>0)PracticeMini27(practiceBounds);
                DrawFrameHud(mini,dock);
                DrawReinforcementButton(ReinforcementBounds(mini,dock));
                DrawEmotes(mini,me);
            }
#endif
            if(localView!=null)DrawEliminations(MobileSafe(area));
            if(localView!=null && hexUI)DrawHex254(area,me);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(localView!=null && !hexPanel && !emoteOpen && !dockMenu)DrawNearl258(dock,me);
            if(dockHover127!=null && !hexPanel && !emoteOpen && aiming==null)Hover127(dockHover127,width,height,true);
#endif
        }

        void DrawSelection(float width, float height) => DrawDeployment(width, height);

        void OpenRoom(bool host,bool loopbackOnly=false,int loopbackPort=-1)
        {
            try
            {
                options.training=false;options.trial=false;
                options.unlocked=CanPickTheresis;
                options.dukeTrialUnlocked=CanPickDuke;
                nativeRoom=new NativeRoom(options,BattleCatalog,host,hostAddress.Trim(),TerminalAlias,
                    loopbackOnly:loopbackOnly,loopbackPort:loopbackPort);
                nativeRoom.Received=ReceiveNative;
                if(host)nativeRoom.MatchForResume=()=>localMatch;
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
            if(m.type=="draft"){SetDraft(m.view);return;}
            if(m.type=="pick"||m.type=="confirm")
            {
                AdvanceDraft(new DraftChoice{player=m.player,pick=m.type=="pick"?m.hero:null,summons=m.type=="confirm"?m.summons:null});
                return;
            }
            if(m.type=="lobby"){ReceiveSeatList();return;}
            if(m.type=="error")
            {
                seatPendingUntil=0;
                if(nativeRoom!=null && !nativeRoom.Host && nativeRoom.PlayerId==null)rejectedRoom=m.error??"入队失败";
                else notice=m.error;
                return;
            }
            if(m.type=="order")
            {
                if(!string.IsNullOrEmpty(localView?.winner))return;
                if(scheduledBattle)remoteOrders.Enqueue(localMatch.ScheduleRemoteOrder(m.player,m.order));
                else localMatch.RemoteOrder(m.player,m.order);
                return;
            }
            if(m.type=="start")
            {
                // Recover only an already playing seat in this same room. The next
                // numbered snapshot reconciles it without rebuilding the arena.
                keepPlan59=m.resumed;
                if(m.resumed){edit59=null;awaitSeat59=false;}
                if(m.resumed && battlefield!=null && activeMap?.id==m.map && localView!=null)return;
                if(draftView!=null)
                {
                    var s=Array.Find(draftView.seats,row=>row.id==LocalId);
                    if(s!=null){options.hero=s.hero;options.summons=s.summons;}
                    draftView=null;
                }
                var map=m.decodedBoard??(string.IsNullOrEmpty(m.view)?NetworkProjection.Map(frontRules,m.map):JsonUtility.FromJson<Config>(m.view).map);
                battlefield?.Dispose();media.Reset();localView=null;activeMap=map;PrepareBattleFloor(map);
                OpenBattlefield(map);
            }
            if(m.type=="snapshot" && battlefield!=null)
            {
                bool initial=localView==null;
                localView=m.decoded??NetworkProjection.Native(m.view);
                battlefield.Sync(localView,options.team,LocalId);
                if(initial)BeginGuestView();else media.Play(localView,LocalId);
                tickDebt=0;
            }
        }

        void DrawRoom()
        {
            GUILayout.Label("Unity LAN   /   TCP "+NativeRoom.Port+"   "+nativeRoom.Map);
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
            if(localMatch==null && !string.IsNullOrEmpty(notice))GUILayout.Label(notice);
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
                    if(me.logos195.canEvolve[i] && GUILayout.Button("进化 "+KeyWord(LayoutKeys(me.hero,MouseScheme)[i])))Order(new BattleOrder{type="evolveLogos195",i=i});
            if(me.hero=="amiya")
            {
                GUILayout.BeginHorizontal();
                foreach(var stance in new[]{("术师","caster"),("近卫","guard"),("医疗","medic")})
                    if(GUILayout.Button(stance.Item1))Order(new BattleOrder{type="amiyaShift1512",form=stance.Item2});
                GUILayout.EndHorizontal();
            }
            if(me.hero=="exusiai" && GUILayout.Button(BeaconCaption53(me)))BeginBeacon53(me);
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
