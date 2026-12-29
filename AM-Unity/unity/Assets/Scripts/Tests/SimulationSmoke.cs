#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Opt-in Windows player test. Use the real deployment, worker and camera.
        // Only -soakRecord creates a recording, isolated alongside its test log.
        void CheckSimulationSmokeArgs()
        {
            var args=Environment.GetCommandLineArgs();
            bool deploymentOnly=Array.IndexOf(args,"-deploymentSmoke")>=0;
            int soak=Array.IndexOf(args,"-soakSeconds");
            int fight=Array.IndexOf(args,"-teamfightSmoke");
            bool emoteTest=Array.IndexOf(args,"-emoteSmoke")>=0;
            bool trioTest=Array.IndexOf(args,"-trioFxSmoke")>=0;
            bool burst=Array.IndexOf(args,"-burst16")>=0;
            bool fourTest=Array.IndexOf(args,"-fourFx17")>=0;
            if(!fourTest && !burst && !trioTest && !emoteTest && !deploymentOnly && soak<0 && fight<0 && Array.IndexOf(args,"-simulationSmoke")<0)return;
            int log=Array.IndexOf(args,"-logFile");
            string folder=log>=0 && log+1<args.Length ? Path.GetDirectoryName(Path.GetFullPath(args[log+1])) : Application.temporaryCachePath;
            if(fourTest)StartCoroutine(RunSimulationSmoke(ExerciseFourFx17(folder)));
            else if(burst)StartCoroutine(RunSimulationSmoke(ExerciseBurst16(folder)));
            else if(trioTest)StartCoroutine(RunSimulationSmoke(ExerciseTrioFx(folder)));
            else if(emoteTest)StartCoroutine(RunSimulationSmoke(ExerciseEmotes(folder)));
            else if(fight>=0)
            {
                if(Application.isBatchMode || fight+1>=args.Length || !File.Exists(args[fight+1]))
                { FailSmoke("-teamfightSmoke requires a fixture file and a visible player window"); return; }
                StartCoroutine(RunSimulationSmoke(ExerciseTeamfight(args[fight+1],folder)));
            }
            else if(soak>=0)
            {
                if(soak+1>=args.Length || !int.TryParse(args[soak+1],out var seconds) || seconds<5 || seconds>86400)
                { FailSmoke("-soakSeconds requires 5..86400 seconds"); return; }
                StartCoroutine(RunSimulationSmoke(ExerciseSoak(folder,seconds)));
            }
            else StartCoroutine(RunSimulationSmoke(deploymentOnly?ExerciseDeployment(folder):ExerciseSimulation(folder)));
        }

        IEnumerator ExerciseEmotes(string folder)
        {
            float deadline=Time.realtimeSinceStartup+60;
            while(!frontReady && loadFailure==null && Time.realtimeSinceStartup<deadline)yield return null;
            SimulationCheck(frontReady && localMatch==null,"Emote test initial state");
            bool? previous=frameHudPreference;
            frameHudPreference=true;
            options.map="sanctuary-forest-185";
            options.hero="chen"; options.team="A";
            options.record=options.training=options.trial=options.draft=false;
            LaunchDeployment(false);
            while((deployment!=null || localView==null || localView.time<.4f) && Time.realtimeSinceStartup<deadline)yield return null;
            var area=DesktopBattleArea(out _);
            var mini=BattleMini(area);
            var tab=EmoteTab(mini);
            Unit Self()=>Array.Find(localView.units,u=>u.id==LocalId);
            SimulationCheck(BattlePointerReady && !WorldInput(area,tab.center),"Button leaks through");
            SimulationCheck(PressEmote(mini,Self(),tab.center,0) && emoteOpen,"Button did not expand");
            for(int i=0;i<6;i++)
            {
                var tile=EmoteChoice(EmoteGrid(tab),i);
                SimulationCheck(EmoteArt.Read(i) && !WorldInput(area,tile.center) && area.Contains(tile.center),"Missing/unsafe tile "+i);
            }
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder,"01-picker");
            int before=orderResults.Count;
            var choice=EmoteChoice(EmoteGrid(tab),2).center;
            SimulationCheck(PressEmote(mini,Self(),choice,0) && !emoteOpen && orderResults.Count==before+1,"Choice did not issue one command");
            while(Self().emote001.seq<=0 && Time.realtimeSinceStartup<deadline && localView.time<5)yield return null;
            var stamp=Self().emote001;
            SimulationCheck(stamp.seq>0 && stamp.id==2 && Mathf.Abs(stamp.end-stamp.start-2.5f)<.01f &&
                Mathf.Abs(Self().emote001ReadyAt-stamp.start-5)<.01f,"Authoritative emote timing");
            SimulationCheck(PressEmote(mini,Self(),tab.center,0) && !emoteOpen,"Cooldown bypass");
            while(localView.time<stamp.start+.4f && Time.realtimeSinceStartup<deadline)yield return null;
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder,"02-emote");
            while(localView.time<stamp.end+.15f && Time.realtimeSinceStartup<deadline)yield return null;
            SimulationCheck(Self().emote001.seq==0 && !EmoteReady(Self()),"Stale bubble");
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder,"03-expired");
            // Test the same menu action without modifying the player's preference.
            bool wasMenu=dockMenu;
            try
            {
                SimulationCheck(frameWindow.fps>0 && frameWindow.tenths>0,"No frame measurement");
                dockMenu=true;
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"04-fps-on");
                ToggleFrameHud(false);
                yield return null;
                yield return new WaitForEndOfFrame();
                SimulationCheck(!ShowFrameHud && frameWindow.fps==0 && battlefield.FrameReadout.width==0,"Frame HUD still present");
                SaveFrontFrame(folder,"05-fps-off");
                ToggleFrameHud(false);
                SimulationCheck(ShowFrameHud,"Frame HUD did not return");
                Debug.Log("PC_FRAME_MENU_PASS on=1 off=1 restored=1");
            }
            finally
            {
                frameHudPreference=previous;
                dockMenu=wasMenu;
            }
            while(localView.time<stamp.start+5.1f && Time.realtimeSinceStartup<deadline)yield return null;
            SimulationCheck(PressEmote(mini,Self(),tab.center,0) && emoteOpen,"Not ready after cooldown");
            ReadPanelKeys(true,false,false);
            SimulationCheck(!emoteOpen,"Escape did not close");
            ExitBattle();
            yield return null;
            SimulationCheck(!emoteOpen && localView==null && emotePendingUntil==0,"Emote state after exit");
            Debug.Log("EMOTE_UI_PASS tiles=6 local=2 display=2.5 cooldown=5 exit=clean");
        }

        IEnumerator RunSimulationSmoke(IEnumerator test)
        {
            while(true)
            {
                try
                {
                    if(!test.MoveNext())break;
                }
                catch(Exception error){FailSmoke(error.ToString());yield break;}
                yield return test.Current;
            }
            Application.Quit(0);
        }

        void SimulationCheck(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message+" t="+localView?.time+" "+notice);
        }

        // Enter through the same asynchronous button path as a player. Keep
        // this timing probe separate from the seeded combat/last-hit fixtures.
        IEnumerator ExerciseDeployment(string folder)
        {
            VerifyPcFrameHud();
            bool trace=Array.IndexOf(Environment.GetCommandLineArgs(),"-traceOpening")>=0;
            float deadline=Time.realtimeSinceStartup+60;
            while(!frontReady && loadFailure==null && Time.realtimeSinceStartup<deadline)yield return null;
            SimulationCheck(frontReady && localMatch==null,"Expected fresh selection");
            controlScheme="lol";
            yield return null;
            for(int run=0;run<3;run++)
            {
                bool cancel=run==1;
                string side=run==2?"E":"A";
                options.map="sanctuary-forest-185";
                options.team=side;
                options.hero=run==2?"silence2":"chen";
                options.record=options.training=options.trial=options.draft=false;
                deadline=Time.realtimeSinceStartup+40;
                if(trace && !cancel)openingTrace=new OpeningTrace(arenaCamera);
                double start=Time.realtimeSinceStartupAsDouble;
                LaunchDeployment(false);
                SimulationCheck(deployment!=null && frontTransition,"Deployment did not start");
                while(deployment!=null && Time.realtimeSinceStartup<deadline)
                {
                    if(cancel && loadingRoot!=null)break;
                    yield return null;
                }
                if(cancel)
                {
                    var root=loadingRoot;
                    SimulationCheck(root!=null && !root.activeInHierarchy,"Missing inactive arena");
                    CloseLocal();
                    yield return null;
                    SimulationCheck(root==null && loadingArena==null && loadingRoot==null && !frontTransition &&
                        deployment==null && localMatch==null && battlefield==null && localView==null,"Staged arena leaked");
                    continue;
                }
                openingTrace?.Mark("observedReady");
                double loadMs=(Time.realtimeSinceStartupAsDouble-start)*1000;
                SimulationCheck(deployment==null && !frontTransition && loadingRoot==null && loadingArena==null &&
#if UNITY_EDITOR
                    openingOperator==null && !openingOverlay && localView?.time==0 && orderResults.Count==0 &&
#else
                    openingOperator==null && !openingOverlay && localView?.time==.001f && orderResults.Count==0 &&
#endif
                    Array.FindAll(localView.roster,u=>u.team=="A").Length==5 &&
                    Array.FindAll(localView.roster,u=>u.team=="E").Length==5 &&
                    Array.Exists(localView.units,u=>u.id==LocalId && u.team==side && u.hero==options.hero),
                    $"Invalid first interactive snapshot side={side} roster={localView?.roster?.Length} hero={options.hero} orders={orderResults.Count} transition={frontTransition}");
                double vmMs=-1,decodeMs=-1;
                localMatch.MeasureOpening=(vm,decode)=>{vmMs=vm;decodeMs=decode;};
                var size=arenaCamera.orthographicSize;
                yield return null;
                openingTrace?.Mark("firstSample");
                float firstMs=Time.unscaledDeltaTime*1000;
                SimulationCheck(Mathf.Approximately(size,arenaCamera.orthographicSize),"Camera resize on first repaint");
                var terrain=FindObjectsOfType<ArenaRelief>();
                SimulationCheck(terrain.Length==1 && terrain[0].Pick(new Ray(Vector3.up*100,Vector3.down),out var hit)
                    && Mathf.Abs(hit.y-terrain[0].Height(0,0))<.01f,"Missing or misaligned playable terrain");
                float longest=firstMs;
                while(localView!=null && localView.time<2 && Time.realtimeSinceStartup<deadline)
                {
                    yield return null;
                    longest=Mathf.Max(longest,Time.unscaledDeltaTime*1000);
                }
                SimulationCheck(localView!=null && localView.time>=2,"Opening did not advance");
                SimulationCheck(vmMs>=0 && decodeMs>=0,"Missing first tick timing");
                openingTrace?.Save(folder,side);
                openingTrace=null;
                Debug.Log(FormattableString.Invariant($"DEPLOY_FIRST side={side} vmMs={vmMs:F2} decodeMs={decodeMs:F2}"));
                Debug.Log($"DEPLOYMENT_TIMING side={side} loadMs={loadMs:F2} firstMs={firstMs:F2} openingMaxMs={longest:F2}");
                ExitBattle();
                yield return null;
                SimulationCheck(terrain[0]==null && localMatch==null && battlefield==null,"Arena survived exit");
            }
            Debug.Log("DEPLOYMENT_PASS 5v5 cold, cancel, rematch, camera and terrain");
        }

        void StartSimulation(string side)
        {
            SimulationCheck(EnsureLocalEngine(),"Local engine");
            // Fix only this VM's random stream before composing the AI roster.
            typeof(EmbeddedMatch).GetMethod("Call",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(localMatch,new object[]{null,"Math.random=(()=>{let seed=42205;return ()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);})();"});
            options.map="sanctuary-forest-185";
            options.hero="chen";options.team=side;
            options.record=options.training=options.trial=options.draft=false;
            Deploy();
            SimulationCheck(scheduledBattle && localView?.time==0 && activeMap.id==options.map &&
                Array.FindAll(localView.roster,u=>u.team=="A").Length==5 &&
                Array.FindAll(localView.roster,u=>u.team=="E").Length==5 &&
                Array.Exists(localView.units,u=>u.id==LocalId && u.team==side && u.hero=="chen" && u.alive),
                "Expected fresh 5v5 deployment for "+side);
        }

        // Isolated endgame fixture, used only by the command-line smoke.
        // Set up the last attack, then let the usual order and tick paths decide the winner.
        void StageFinalAttack()
        {
            const string setup=@"(()=>{
                const p=battle.players.find(u=>u.id==='local');
                const target=battle.units.find(u=>u.kind==='base' && u.team!==p.team);
                battle.t=1800;
                for(const tower of battle.units)if(tower.kind==='tower' && tower.team===target.team){
                    tower.alive=false;tower.hp=0;
                }
                Object.assign(p,{x:target.x-2,z:target.z,dest:null,path:null,input:{x:0,z:0}});
                target.hp=1;
            })();";
            typeof(EmbeddedMatch).GetMethod("Call",BindingFlags.NonPublic|BindingFlags.Instance)
                .Invoke(localMatch,new object[]{null,setup});
            var goal=Array.Find(localMatch.Step(0).units,u=>u.kind=="base" && u.team!=options.team);
            SimulationCheck(goal!=null && goal.hp==1,"Last hit fixture");
            LocalPoint(new Point{x=goal.x,z=goal.z},goal);
        }

        IEnumerator ExerciseSimulation(string folder)
        {
            float deadline=Time.realtimeSinceStartup+30;
            while(!frontReady && loadFailure==null && Time.realtimeSinceStartup<deadline)yield return null;
            SimulationCheck(frontReady,"Menu "+loadFailure);
            controlScheme="ark";
            StartSimulation("A");
            Unit Player()=>Array.Find(localView.units,u=>u.id==LocalId);
            var spawn=Player();
            bool moved=false,cast=false,pose=false;
            int damage=0,peakUnits=0,longFrames=0;
            float nextChase=0,firstCast=-1;
            var samples=new System.Collections.Generic.List<float>[4];
            for(int i=0;i<samples.Length;i++)samples[i]=new System.Collections.Generic.List<float>(2600);
            float maxFrame=0,started=Time.realtimeSinceStartup;
            deadline=started+105;
            Snapshot previous=null;
            var actor=GameObject.Find(LocalId)?.GetComponent<SpriteRenderer>();
            SimulationCheck(actor!=null,"Missing player model");
            while(localView!=null && localView.time<61 && Time.realtimeSinceStartup<deadline)
            {
                yield return null;
                SimulationCheck(localView!=null,"Battle stopped");
                if(localView.time>2)
                {
                    maxFrame=Mathf.Max(maxFrame,Time.unscaledDeltaTime);
                    int phase=localView.time<37.5f?0:!cast?1:localView.time<firstCast+1?2:3;
                    samples[phase].Add(Time.unscaledDeltaTime*1000);
                    if(Time.unscaledDeltaTime>.05f)
                    {
                        if(++longFrames<=10)Debug.Log($"SIMULATION_LONG_FRAME t={localView.time:F2} ms={Time.unscaledDeltaTime*1000:F1}");
                    }
                }
                if(cast && !pose && actor.sprite!=null)pose=actor.sprite.name.StartsWith("Q_",StringComparison.Ordinal);
                if(previous==localView)continue;
                previous=localView;
                peakUnits=Math.Max(peakUnits,localView.units.Length);
                if(localView.time>=37.5f && !moved)
                {
                    Order(new BattleOrder{type="learn",i=0});
                    LocalPoint(new Point{x=0,z=0},null);
                    moved=true;
                }
                if(localView.time<54.9f)continue;
                var me=Player();
                if(!cast)
                {
                    SimulationCheck(me.skillLv[0]==1 && Mathf.Abs(me.x-spawn.x)>20,"Learning Q or movement");
                    Unit target=null;
                    float nearest=float.PositiveInfinity;
                    foreach(var u in localView.units)
                    {
                        if(!u.alive || u.team!="E" || (u.kind!="hero" && u.kind!="minion"))continue;
                        float d=(u.x-me.x)*(u.x-me.x)+(u.z-me.z)*(u.z-me.z);
                        if(d<nearest){nearest=d;target=u;}
                    }
                    // The 2.5.4 waves may miss center on this map. Follow the
                    // nearest visible enemy until the same six-unit test range.
                    if(target==null || nearest>=36)
                    {
                        if(localView.time>=nextChase)
                        {
                            nextChase=localView.time+.5f;
                            if(target!=null)LocalPoint(new Point{x=target.x,z=target.z},null);
                            else LocalPoint(new Point{x=12,z=12},null);
                            Debug.Log($"SIMULATION_CHASE me={me.x:F1},{me.z:F1} target={target?.id} dist={Mathf.Sqrt(nearest):F1} alive={me.alive}");
                        }
                        continue;
                    }
                    firstCast=localView.time;
                    BattleHotkey("skill",0);
                    LocalPoint(new Point{x=target.x,z=target.z},target);
                    cast=true;
                }
                if(damage==0 && me.skillCd[0]>0)
                    foreach(var ev in localView.events)
                        if(ev.type=="hit" && ev.from==LocalId && ev.audioSlot==0 && ev.n>0){damage=(int)ev.n;break;}
            }
            float elapsed=Time.realtimeSinceStartup-started;
            var phases=new[]{"opening","moving","firstQ","combat"};
            for(int i=0;i<samples.Length;i++)
            {
                var list=samples[i];if(list.Count==0)continue;
                list.Sort();
                Debug.Log($"SIMULATION_STATS phase={phases[i]} n={list.Count} median={list[list.Count/2]:F2} p95={list[(list.Count-1)*95/100]:F2} max={list[list.Count-1]:F2}");
            }
            SimulationCheck(localView!=null && localView.time>=61 && pose && damage>0,
                $"Normal match timeout or no Q hit. cast={cast} pose={pose} damage={damage}");
            Debug.Log($"SIMULATION_COMBAT time={localView.time:F2} wall={elapsed:F2}s peakUnits={peakUnits} maxFrame={1000*maxFrame:F1}ms over50ms={longFrames} Q={damage} hp={Player().hp}");
            CaptureSimulation(Path.Combine(folder,"simulation.png"));
            var engine=localMatch;
            ExitBattle();
            yield return null;
            SimulationCheck(!engine.CanSchedule && localMatch==null && localView==null && battlefield==null &&
                pendingStep==null && orderResults.Count==0 && actor==null,"Leaked first match");
            StartSimulation("E");
            var second=Player();
            SimulationCheck(second.x*spawn.x<0 && second.skillLv[0]==0,"Wrong side or stale skill");
            // Let allies clear the fountain so their hit boxes do not overlap ours.
            deadline=Time.realtimeSinceStartup+10;
            while(localView!=null && localView.time<2 && Time.realtimeSinceStartup<deadline)yield return null;
            second=Player();
            // Choose a point on the ground directly under the model. A unit
            // pick here must still find us, but Flash must use the terrain.
            // Cover the actual screen coordinates (plate bounds use UI space).
            // Search the visible player silhouette: team E reverses the camera
            // and a fixed +Z offset can now land on an allied operator.
            var area=new Rect(0,0,Screen.width/InterfaceScale,Screen.height/InterfaceScale);
            var foot=GameObject.Find(LocalId).transform.position;
            Vector2 cursor=default;
            Vector3 world=default;
            bool overlap=false;
            for(int y=14;y>=1 && !overlap;y--)
            {
                var vp=arenaCamera.WorldToViewportPoint(foot+Vector3.up*(y*.25f));
                cursor=new Vector2(vp.x*area.width,(1-vp.y)*area.height);
                Unit picked=null;
                battlefield.TouchPoint(area,cursor,options.team,true,(_,unit)=>picked=unit);
                if(picked?.id!=LocalId || !battlefield.TryGroundPoint(area,cursor,out world))continue;
                float delta=Vector2.Distance(new Vector2(second.x,second.z),new Vector2(world.x,world.z));
                overlap=delta>=1.8f && delta<=3.6f;
            }
            SimulationCheck(overlap,"Flash cursor must overlap the player");
            BattleHotkey("summon",0);
            SimulationCheck(aiming=="summon","Flash must wait for a click");
            DispatchBattlePress(0,area,cursor,Time.frameCount);
            deadline=Time.realtimeSinceStartup+5;
            while(localView!=null && localView.time<2.25f && Time.realtimeSinceStartup<deadline)yield return null;
            var flashed=Player();
            float travel=Vector2.Distance(new Vector2(second.x,second.z),new Vector2(flashed.x,flashed.z));
            SimulationCheck(flashed.sumCd[0]>0 && travel>1 &&
                Mathf.Abs(flashed.x-world.x)<.5f && Mathf.Abs(flashed.z-world.z)<.5f,"Flash consumed without moving to cursor");
            Debug.Log($"SIMULATION_FLASH distance={travel:F2} cooldown={flashed.sumCd[0]:F2}");
            LocalPoint(new Point{x=0,z=0},null);
            deadline=Time.realtimeSinceStartup+10;
            while(localView!=null && localView.time<3 && Time.realtimeSinceStartup<deadline)yield return null;
            SimulationCheck(localView!=null && Mathf.Abs(Player().x-flashed.x)>1,"Second match did not move");
            StageFinalAttack();
            deadline=Time.realtimeSinceStartup+8;
            while(localView!=null && string.IsNullOrEmpty(localView.winner) && Time.realtimeSinceStartup<deadline)
                yield return null;
            SimulationCheck(localView?.winner=="E" && pendingStep==null &&
                JsonUtility.FromJson<Snapshot>(localMatch.TeamView("A")).winner=="E","Final team views");
            var complete=localView;
            // The score panel follows the optional core destruction cinematic.
            float resultDeadline=Time.realtimeSinceStartup+6;
            while(finale257!=null && Time.realtimeSinceStartup<resultDeadline)yield return null;
            SimulationCheck(finale257==null,"Core finale did not return to results");
            yield return new WaitForSecondsRealtime(.2f);
            SimulationCheck(complete==localView && localMatch.Step(5).time==complete.time,"Match advanced after victory");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-prtsScoreSmoke")>=0)
            {
                yield return new WaitForEndOfFrame();
                SimulationCheck(scoreHead!=null && complete.roster.Length==10 && !TouchInterface,"PC results panel");
                for(int i=0;i<complete.roster.Length;i++)
                    SimulationCheck(scoreEntries[i].total==ScoreTotalGold(complete.roster[i]),"Final score economy");
                SaveFrontFrame(folder,"78-prts-results");
                Debug.Log("PORT_PRTS_RESULTS_PASS rows=10 winner="+complete.winner);
            }
            Debug.Log("SIMULATION_END_PASS final attack, both perspectives, frozen clock");
            ExitBattle();
            Debug.Log("SIMULATION_PASS 5v5 movement, Q animation and damage, cleanup, opposite team rematch");
        }

        void CaptureSimulation(string path)
        {
            var previous=arenaCamera.rect;
            var target=arenaCamera.targetTexture;
            var active=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(1280,720,24);
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                arenaCamera.targetTexture=rt;
                battlefield.Viewport(new Rect(0,0,1,1));
                arenaCamera.Render();
                RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,1280,720),0,0);
                image.Apply();
                File.WriteAllBytes(path,image.EncodeToPNG());
            }
            finally
            {
                arenaCamera.targetTexture=target;
                battlefield.Viewport(previous);
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(rt);
                Destroy(image);
            }
        }
    }
}
#endif
