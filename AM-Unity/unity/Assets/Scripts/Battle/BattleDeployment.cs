using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        Coroutine deployment;
        GameObject loadingRoot;
        AsyncInstantiateOperation<ArenaArt> loadingArena;
        Unit openingOperator;
        bool openingOverlay;

        void ReleaseDeploymentArt()
        {
            openingOperator=null;
            openingOverlay=false;
            if (loadingArena!=null && !loadingArena.isDone) loadingArena.Cancel();
            loadingArena=null;
            if (loadingRoot!=null) Battlefield.DestroyOwned(loadingRoot);
            loadingRoot=null;
        }

        // A disabled parent keeps renderers, colliders and markers out of the
        // current scene until the authoritative map agrees with the selection.
        void StageArena(GameObject asset)
        {
            if (asset==null || !asset.TryGetComponent<ArenaArt>(out var prefab)) return;
            loadingRoot=new GameObject("Deploying arena");
            loadingRoot.SetActive(false);
            loadingArena=UnityEngine.Object.InstantiateAsync(prefab,loadingRoot.transform);
        }

        static IEnumerator PreparePickingMeshes(GameObject prefab,System.Threading.Tasks.Task roster)
        {
            // Cook small picking meshes in slices while the VM is busy.
            // The meshes keep their authored collision options and shape.
            var relief=prefab==null?null:prefab.GetComponentInChildren<ArenaRelief>(true);
            if (relief?.tiles!=null)
            {
                double start=Time.realtimeSinceStartupAsDouble;
                foreach (var tile in relief.tiles)
                {
                    if (roster.IsCompleted) break;
                    var mesh=tile==null?null:tile.sharedMesh;
                    if (mesh==null || !mesh.isReadable) continue;
                    Physics.BakeMesh(mesh.GetInstanceID(),tile.convex,tile.cookingOptions);
                    if (Time.realtimeSinceStartupAsDouble-start<.0015) continue;
                    yield return null;
                    start=Time.realtimeSinceStartupAsDouble;
                }
            }
        }

        void LaunchDeployment(bool trial, bool fromDraft=false, bool dukeTrial=false, DraftView completed115=null)
        {
            if (frontTransition || deployment!=null || battlefield!=null || room!=null || nativeRoom!=null) return;
#if UNITY_STANDALONE_WIN
            if(trial)
            {
                if(playingReplay!=null || localView!=null || connected || !string.IsNullOrEmpty(token))
                { notice="请先回到主菜单，再开始试炼";return; }
                options.unlocked=CanPickTheresis;
                options.dukeTrialUnlocked=CanPickDuke;
                var reason=TrialProgress29.EntryError(options.hero,dukeTrial,options.unlocked,options.dukeTrialUnlocked);
                if(reason!=null){notice=reason;return;}
            }
#endif
            if(trial)options.hexMode=false;
            options.trial=trial;
            options.dukeTrial=trial && dukeTrial;
            if (trial) { options.training=false; options.team="A"; }
            loadingSeats=null;
            frontTransition=true;
#if UNITY_STANDALONE_WIN
            // The selected trial makes its rival public before the match thread is ready.
            // Warm only the card. Do not create an actor or reveal an unconfirmed pick.
            if(trial)RequestPrts(dukeTrial?"duke234":"theresis");
#endif
            loadStage="正在连接本地作战终端";
            loadFraction=.05f;
            notice="";
#if UNITY_STANDALONE_WIN
            deployment=StartCoroutine(RunDeployment(PrepareDeployment(fromDraft,solo87:true,standard92:TakeStandard92(fromDraft),completed115:completed115)));
#else
            deployment=StartCoroutine(RunDeployment(PrepareDeployment(fromDraft,solo87:true)));
#endif
        }

        void CancelDeployment()
        {
#if UNITY_STANDALONE_WIN
            standardRequested92=false;
#endif
            ReleaseDeploymentArt();
#if UNITY_STANDALONE_WIN
            loadingSeats=null;
#endif
            if (deployment==null) return;
            StopCoroutine(deployment);
            deployment=null;
            frontTransition=false;
        }

        IEnumerator RunDeployment(IEnumerator work)
        {
            // Even a cached deployment must leave the button's IMGUI event first.
            yield return null;
            while (true)
            {
#if UNITY_STANDALONE_WIN
                openingTrace?.Mark("sliceBegin");
#endif
                try { if (!work.MoveNext()) break; }
                catch (Exception e)
                {
                    deployment=null;
                    frontTransition=false;
                    CloseLocal();
                    notice="部署失败，已返回编成页。"+e.Message;
                    Debug.LogException(e);
                    yield break;
                }
#if UNITY_STANDALONE_WIN
                openingTrace?.Mark("sliceEnd");
#endif
                yield return work.Current;
            }
#if UNITY_STANDALONE_WIN
            openingTrace?.Mark("sliceEnd");
            openingTrace?.Mark("releaseBegin");
#endif
            ReleaseDeploymentArt();
            loadingSeats=null;
            TrimPrts(options.hero);
#if UNITY_STANDALONE_WIN
            openingTrace?.Mark("releaseEnd");
#endif
            deployment=null;
            frontTransition=false;
        }

#if UNITY_STANDALONE_WIN
        static string BotSecond115(string lane)=>lane=="jungle"?"smite":"heal";

        // Only the VS cards need this information. Do not change the simulation roster
        // or publish draft choices again after the match clock starts.
        static Unit[] VersusCards115(Unit[] roster,DraftView completed)
        {
            if(roster?.Length!=10 || completed?.phase!="complete" || completed.teamSize!=5 ||
                completed.seats?.Length!=10)return roster;
            Unit[] cards=null;
            for(int i=0;i<roster.Length;i++)
            {
                var row=roster[i];
                if(row==null || row.summons?.Length>=2 || string.IsNullOrEmpty(row.id) ||
                    string.IsNullOrEmpty(row.hero))continue;
                foreach(var seat in completed.seats)
                {
                    if(seat==null || !seat.bot || seat.id!=row.id || seat.team!=row.team ||
                        seat.hero!=row.hero || string.IsNullOrEmpty(seat.lane163) ||
                        seat.summons?.Length!=2 || string.IsNullOrEmpty(seat.summons[0]))continue;
                    cards??=(Unit[])roster.Clone();
                    cards[i]=new Unit{id=row.id,team=row.team,hero=row.hero,name=row.name,
                        summons=new[]{seat.summons[0],BotSecond115(seat.lane163)}};
                    break;
                }
            }
            return cards??roster;
        }

        bool SoloDraft110 => localMatch!=null && nativeRoom==null && room==null && playingReplay==null &&
            !connected && string.IsNullOrEmpty(token) && options.draft && !options.training && !options.trial &&
            !(options.seats?.Length>0) && !(options.scrim?.Length>0);

        bool ChooseLane110(string draftId,string lane)
        {
            if(!SoloDraft110 || busy || frontTransition || draftView?.teamSize!=5 || draftView.id!=draftId ||
                string.IsNullOrEmpty(lane) || draftView.remainingMs<=0)return false;
            var mine=Array.Find(draftView.seats,s=>s.id==LocalId);
            if(mine==null || mine.bot || !string.IsNullOrEmpty(mine.hero))return false;
            try
            {
                string update=localMatch.ChooseLane110(draftId,lane);
                if(string.IsNullOrEmpty(update))return false;
                SetDraft(update);
                return true;
            }
            catch(Exception e){notice=e.Message;return false;}
        }
#endif

        IEnumerator PrepareDeployment(bool fromDraft,bool solo87=false,bool standard92=false,DraftView completed115=null)
        {
            const string sanctuary="sanctuary-forest-185";
            var assets=new List<ResourceRequest>();
#if UNITY_STANDALONE_WIN
            var laterano=standard92?new SanctuaryLoad92(assets):null;
            bool prepareArena=!standard92 && options.map==sanctuary && !options.trial && (!options.draft || fromDraft);
            ResourceRequest arenaRequest=null,guardianRequest=null;
            bool courtRequested=options.trial && options.dukeTrial;
            bool duelRequest=options.trial || options.map==DuelArt220.Id;
            string duelChoice=courtRequested?DuelArt220.Court:DuelArt220.Choice;
            if(duelRequest && duelChoice!=DuelArt220.Steel)
            {
                // Public map art only. Overlap IO with VM setup and first snapshot.
                guardianRequest=Resources.LoadAsync<TextAsset>("Guardian");
                assets.Add(Resources.LoadAsync<Shader>("Spire"));
                assets.Add(Resources.LoadAsync<Shader>("FaithGuardian"));
                if(duelChoice==DuelArt220.Sky)Battlefield.QueueSkyCourt(assets);
                else
                {
                    assets.Add(Resources.LoadAsync<Shader>("Court254/Surface"));
                    assets.Add(Resources.LoadAsync<TextAsset>("Court254/Scene"));
                    assets.Add(Resources.LoadAsync<Texture2D>("Court254/Minimap"));
                    foreach(string layer in new[]{"Layer0","Layer3","Layer4","Layer10"})
                        assets.Add(Resources.LoadAsync<Texture2D>("Court254/"+layer));
                }
            }
#endif
            if (localMatch==null)
            {
                localMatch=new EmbeddedMatch(true, true, matchSettings);
#if UNITY_STANDALONE_WIN
                // A cold solo match initializes V8 on the owner thread. Fetch
                // the immutable prefab concurrently. Stage only after Ready,
                // so cancellation never touches a half-initialized engine.
                if(prepareArena)arenaRequest=Resources.LoadAsync<GameObject>("Battlefields/"+sanctuary);
#endif
                while (!localMatch.Ready.IsCompleted) yield return null;
                localMatch.Ready.GetAwaiter().GetResult();
                ConfigureCatalog();
            }
            if (options.draft && !options.trial && !fromDraft)
            {
                // Draft completion re-enters this path with the confirmed seats.
#if UNITY_STANDALONE_WIN
                if(solo87 && SoloDraft110)SetDraft(localMatch.BeginSoloDraft110(options));
                else
#endif
                    SetDraft(localMatch.BeginDraft(options));
                yield break;
            }
            loadFraction=.35f;
            loadStage="正在部署双方阵容";
            // Native hosts also call PrepareDeployment(true). Only LaunchDeployment
            // opts in. Recheck the session after yielding for assets and the VM.
            bool single=solo87 && nativeRoom==null && room==null && playingReplay==null &&
                !connected && string.IsNullOrEmpty(token);
            byte[] layer92=null;
#if UNITY_STANDALONE_WIN
            if(standard92)
            {
                if(!laterano.MapRequest.isDone)yield return laterano.MapRequest;
                if(!laterano.SceneRequest.isDone)yield return laterano.SceneRequest;
                if(!single || !CanSelectStandard92 || options.map!=sanctuary || options.trial || !localMatch.CanSchedule)
                    throw new InvalidOperationException("标准圣堂仅限本机 5V5 演习");
                layer92=laterano.MapBytes();
                laterano.StartGeometry();
            }
#endif
            if (!localMatch.CanSchedule) { BeginLocal(single); yield break; }

            var begin=localMatch.ScheduleBegin(options,single,layer92);
            // The match thread is generating the roster. Use that time to
            // stage the known 5v5 arena before attaching it to a field.
            SkillLibrary.OpeningData cueData=null;
            assets.Add(Resources.LoadAsync<Shader>(BattleEffectPool.ShaderPath));
            var queued=new HashSet<string>();
            void QueueArt(string hero)
            {
                if (string.IsNullOrEmpty(hero) || !queued.Add(hero)) return;
                assets.Add(Resources.LoadAsync<GameObject>("Operators/"+hero));
                assets.Add(Resources.LoadAsync<TextAsset>("Actors/"+hero));
                Battlefield.QueueCompanions(hero,assets);
#if UNITY_STANDALONE_WIN
                AutumnEffects.QueueArt(hero,assets);
#endif
            }
#if UNITY_STANDALONE_WIN
            // Queue the arena before any operator art, then overlap
            // public art with roster generation. Picks are hints only. Never
            // instantiate, reveal, or initialize actors from lobby data.
            double started=Time.realtimeSinceStartupAsDouble;
            if(prepareArena && arenaRequest==null)arenaRequest=Resources.LoadAsync<GameObject>("Battlefields/"+sanctuary);
            // The four public indices contain no units or game state. Warm one
            // per wait frame and keep texture requests behind confirmed picks.
            cueData=new SkillLibrary.OpeningData();
            QueuePrtsSpells(assets);
            EmoteArt.Warm(assets);
            if(prepareArena || standard92)
            {
                assets.Add(Resources.LoadAsync<Shader>("Spire"));
                assets.Add(Resources.LoadAsync<Shader>("FaithGuardian"));
                guardianRequest=Resources.LoadAsync<TextAsset>("Guardian");
            }
            void Prefetch(string id)
            {
                if (string.IsNullOrEmpty(id) || queued.Contains(id)) return;
                foreach (var h in localMatch.Catalog.heroes)
                {
                    if (h.id!=id) continue;
                    QueueArt(id);
                    RequestPrts(id);
                    return;
                }
            }
            Prefetch(options.hero);
            if(queued.Contains(options.hero))media.QueueDockIcons(assets,options.hero,options.summons);
            if(!options.trial && !options.draft)
            {
                if(options.scrim!=null)foreach(var id in options.scrim)Prefetch(id);
                else if(options.seats!=null)foreach(var seat in options.seats)Prefetch(seat?.hero);
            }
            int hinted=queued.Count;
#endif
            if (!standard92 && options.map==sanctuary && !options.trial)
            {
#if UNITY_STANDALONE_WIN
                var asset=arenaRequest;
#else
                var asset=Resources.LoadAsync<GameObject>("Battlefields/"+sanctuary);
#endif
                if (!asset.isDone) yield return asset;
                var prefab=asset.asset as GameObject;
                StageArena(prefab);
                var tiles=PreparePickingMeshes(prefab,begin);
                while (tiles.MoveNext())
                {
                    cueData?.Advance();
                    yield return tiles.Current;
                }
            }
            while (!begin.IsCompleted)
            {
                cueData?.Advance();
                yield return null;
            }
            var (map,view)=begin.GetAwaiter().GetResult();
#if UNITY_STANDALONE_WIN
            bool stageCourt=courtRequested && map.id=="prts-duel149h" && view.dukeChests234?.version==1;
            bool stageSky=map.id==DuelArt220.Id && duelChoice==DuelArt220.Sky && !stageCourt;
            bool stageRed=map.id==DuelArt220.Id && (duelChoice==DuelArt220.Court || stageCourt);
            double rosterReady=Time.realtimeSinceStartupAsDouble;
            int parsedDuringRoster=cueData.Parsed;
#endif
            loadingSeats=view.roster;
#if UNITY_STANDALONE_WIN
            if(solo87 && fromDraft && SoloDraft110)loadingSeats=VersusCards115(view.roster,completed115);
            completed115=null;
#endif
            prtsMapName=map.id;
            foreach(var entry in localMatch.Catalog.maps)if(entry.id==map.id)prtsMapName=entry.name;
#if UNITY_STANDALONE_WIN
            if(standard92)prtsMapName=Sanctuary92.Title;
            if(map.id==DuelArt220.Id)prtsMapName=DuelArt220.Title(stageCourt?DuelArt220.Court:duelChoice)+" · 1V1";
#endif
            if(loadingSeats!=null)foreach(var seat in loadingSeats)
                if(!string.IsNullOrEmpty(seat?.hero))RequestPrts(seat.hero);
            loadFraction=.70f;
            loadStage="正在准备战场与干员";
            // Preload the public lineup once per distinct hero. A roster seat
            // supplies an asset key only. Spawn exclusively from visible units below.
            if (!standard92 && loadingArena==null && !string.IsNullOrEmpty(map.id) && !map.id.StartsWith("custom-",StringComparison.Ordinal))
                assets.Add(Resources.LoadAsync<GameObject>("Battlefields/"+map.id));
            var heroes=new HashSet<string>();
            void QueueHero(string hero)
            {
                if (!string.IsNullOrEmpty(hero) && heroes.Add(hero)) QueueArt(hero);
            }
            foreach (var unit in view.units)
            {
                if (unit.kind!="hero") continue;
                QueueHero(unit.hero);
                if (unit.id==LocalId)
                {
                    media.QueueDockIcons(assets,unit.hero,options.summons,TouchInterface?null:view.roster);
                    openingOperator=unit;
                }
            }
            if (view.roster!=null)
                foreach (var seat in view.roster) QueueHero(seat?.hero);
#if UNITY_STANDALONE_WIN
            // This job belongs to this deployment only. A cancelled deployment
            // cannot publish geometry into the next battlefield. Read TextAsset
            // here, then overlap the CPU unpack with operator setup.
            System.Threading.Tasks.Task<GuardianGeometry.Decoded> guardianJob=null;
            if(guardianRequest!=null)
            {
                if(!guardianRequest.isDone)yield return guardianRequest;
                if(guardianRequest.asset is TextAsset binary)
                {
                    var raw=binary.bytes;
                    openingTrace?.Mark("towerDecodeQueued");
                    guardianJob=System.Threading.Tasks.Task.Run(()=>new GuardianGeometry.Decoded(raw));
                    // If this coroutine is discarded, still observe decoding failures.
                    _=guardianJob.ContinueWith(t=>{_=t.Exception;},
                        System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
                }
            }
#endif
            for (int i=0;i<assets.Count;i++)
            {
                if (assets[i].isDone) continue;
                loadFraction=.70f+.13f*i/assets.Count;
                cueData?.Advance();
                yield return assets[i];
            }
            if(loadingSeats!=null)
            {
                foreach(var seat in loadingSeats)
                {
                    var request=ArtFor(seat?.hero)?.request;
                    if(request!=null&&!request.isDone)yield return request;
                }
                cueData?.Advance();
                yield return null;
            }
            loadFraction=.83f;
#if UNITY_STANDALONE_WIN
            double artReady=Time.realtimeSinceStartupAsDouble;
#endif
            ArenaArt prepared=null;
            if (loadingArena!=null && map.id==sanctuary && (map.unityJungle==MapData.SanctuaryLayout || map.GrandSanctuary))
            {
                if (!loadingArena.isDone) yield return loadingArena;
                var result=loadingArena.Result;
                if (result!=null && result.Length>0 && result[0]!=null && result[0].mapId==map.id) prepared=result[0];
            }
            // Set up the fog material and camera before the terrain renderers
            // are enabled. Avoid combining their first draw with scene creation.
            if (prepared!=null) prepared.gameObject.SetActive(false);
            double setupStart=Time.realtimeSinceStartupAsDouble;
#if UNITY_STANDALONE_WIN
            double sceneReady=Time.realtimeSinceStartupAsDouble;
#endif
#if UNITY_STANDALONE_WIN
            if(standard92)
            {
                while(!laterano.Job.IsCompleted)yield return null;
                var geometry=laterano.Finish(map);
                activeMap=map;
                arena.Clear(); // Legacy/Sanctuary185 supplies the hidden base. Skip a redundant CPU floor raster.
                OpenBattlefield(map);
                var stage=battlefield.StageSanctuary92(laterano,geometry);
                while(stage.MoveNext())yield return stage.Current;
                StartRecording(); // Only after the selected scene has actually been installed.
            }
            else
#endif
            PrepareLocalField(map,prepared);
            ReleaseDeploymentArt();
            battlefield.PrepareCamera(view,LocalId);
            if (prepared!=null)
            {
                if (Time.realtimeSinceStartupAsDouble-setupStart>=.004) yield return null;
                prepared.gameObject.SetActive(true);
            }
            loadFraction=.86f;
            loadStage="正在同步战斗状态";
            yield return null;
            double sliceStart=Time.realtimeSinceStartupAsDouble;
            battlefield.PrepareEffects();
            // Queue the local loadout before any AI seats. Let it load during
            // the existing metadata/mesh passes instead of on the first cast.
#if UNITY_STANDALONE_WIN
            double cuesStart=Time.realtimeSinceStartupAsDouble;
#endif
            battlefield.PrepareOpeningCues(options.hero,cueData);
#if UNITY_STANDALONE_WIN
            double cuesSeconds=Time.realtimeSinceStartupAsDouble-cuesStart;
#endif
            if (heroes.Contains("ines")) battlefield.PrepareUnitArt("Units/inesSentry");
            if (Time.realtimeSinceStartupAsDouble-sliceStart>=.004)
            {
                yield return null;
                sliceStart=Time.realtimeSinceStartupAsDouble;
            }
            // Resolve the metadata while the loading screen is still up.
            // Loading a prefab alone leaves parsing and skill setup until reveal.
#if UNITY_STANDALONE_WIN
            if(stageCourt && heroes.Contains("duke234"))
            {
                battlefield.PrepareTrialLord();
                if(Time.realtimeSinceStartupAsDouble-sliceStart>=.004)
                {
                    yield return null;
                    sliceStart=Time.realtimeSinceStartupAsDouble;
                }
            }
#endif
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var epicWarmup=battlefield.PrepareEpics258();
            while(epicWarmup.MoveNext())
            {
                if(Time.realtimeSinceStartupAsDouble-sliceStart<.003)continue;
                yield return null;
                sliceStart=Time.realtimeSinceStartupAsDouble;
            }
#endif
            foreach(var hero in heroes)
            {
                battlefield.PrepareHeroArt(hero);
                if(Time.realtimeSinceStartupAsDouble-sliceStart<.003)continue;
                yield return null;
                sliceStart=Time.realtimeSinceStartupAsDouble;
            }
            loadFraction=.91f;
            foreach (var unit in view.units)
            {
                if (unit.kind!="hero" || !unit.alive) continue;
                battlefield.PrepareHero(unit,options.team);
                if (Time.realtimeSinceStartupAsDouble-sliceStart<.004) continue;
                yield return null;
                sliceStart=Time.realtimeSinceStartupAsDouble;
            }
#if UNITY_STANDALONE_WIN
            // The first authoritative, visibility-filtered frame already
            // contains the real tower IDs. Only prepare the authored 5v5
            // structures. Keep court detection and the trial pool in Sync.
            if(standard92 || stageSky || stageRed || (prepared!=null && prepareArena))
            {
                if(stageRed)battlefield.PrepareTrialHall();
                if(stageSky)battlefield.PrepareSkyCourt();
                if(guardianJob!=null)
                {
                    openingTrace?.Mark("towerDecodeWait");
                    while(!guardianJob.IsCompleted)
                    {
                        yield return null;
                        sliceStart=Time.realtimeSinceStartupAsDouble;
                    }
                    battlefield.StageGuardian(guardianJob.GetAwaiter().GetResult());
                    guardianJob=null;
                    openingTrace?.Mark("towerDecodeReady");
                }
                foreach(var unit in view.units)
                {
                    if(unit.kind!="tower" && !((stageRed || stageSky) && unit.kind=="base"))continue;
                    if(Time.realtimeSinceStartupAsDouble-sliceStart>=.003)
                    {
                        yield return null;
                        sliceStart=Time.realtimeSinceStartupAsDouble;
                    }
                    openingTrace?.Mark("towerBegin");
                    if(standard92 || stageSky || stageRed)battlefield.PrepareTrialStructure(unit,options.team);
                    else battlefield.PrepareDefence(unit,options.team);
                    openingTrace?.Mark("towerEnd");
                }
                if(Time.realtimeSinceStartupAsDouble-sliceStart>=.003)yield return null;
            }
#endif
            loadFraction=.95f;
            loadStage="正在准备战斗界面";
            sliceStart=Time.realtimeSinceStartupAsDouble;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // At t=0 the isolated trial has a single, immutable, already
            // visibility-filtered frame. Keep localView unpublished until
            // CommitLocalView has finished its normal one-time initialization.
            if(stageCourt && room==null && nativeRoom==null && localView==null && playingReplay==null)
            {
                var field=battlefield;
                var engine=localMatch;
                if(field.StageTrial70(view,options.team,LocalId))
                {
                    if(Time.realtimeSinceStartupAsDouble-sliceStart>=.004)
                    {
                        yield return null;
                        // CloseLocal normally stops the entire coroutine.
                        // Never continue an old trial in a replacement match.
                        if(!ReferenceEquals(field,battlefield) || !ReferenceEquals(engine,localMatch))
                            throw new InvalidOperationException("Trial changed during opening");
                        sliceStart=Time.realtimeSinceStartupAsDouble;
                    }
                }
            }
#endif
#if UNITY_STANDALONE_WIN
            openingTrace?.Mark("syncBegin");
#endif
            CommitLocalView(view);
#if UNITY_STANDALONE_WIN
            openingTrace?.Mark("syncEnd");
#endif
#if UNITY_STANDALONE_WIN
            double heroesReady=Time.realtimeSinceStartupAsDouble;
#endif
            // Leave expensive first sync and first label layout on separate
            // frames. Never wait for a repaint in a minimized game window.
            if (Time.realtimeSinceStartupAsDouble-sliceStart>=.004) yield return null;
            loadFraction=.99f;
            openingOverlay=true;
            yield return null;
            // The initial auto-shop preference can be the only queued command.
            // Drain it before input is allowed, without advancing the simulation.
            while(orderResults.Count>0)
            {
                CollectLiveFrame();
                if(orderResults.Count>0)yield return null;
            }
            loadFraction=1;
#if UNITY_STANDALONE_WIN
            if(soakActive)
            {
                var done=Time.realtimeSinceStartupAsDouble;
                Debug.Log(FormattableString.Invariant($"DEPLOY_CUES rosterParsed={parsedDuringRoster} earlyParsed={cueData.Parsed} parseMs={cueData.ParseSeconds*1000:F2} openingMs={cuesSeconds*1000:F2}"));
                Debug.Log(FormattableString.Invariant($"DEPLOY_STAGES hinted={hinted} confirmed={heroes.Count} rosterMs={(rosterReady-started)*1000:F2} artWaitMs={(artReady-rosterReady)*1000:F2} arenaWaitMs={(sceneReady-artReady)*1000:F2} setupMs={(heroesReady-sceneReady)*1000:F2} readyMs={(done-heroesReady)*1000:F2}"));
            }
#endif
        }
    }
}
