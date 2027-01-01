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
            if(!deploymentOnly && soak<0 && fight<0 && Array.IndexOf(args,"-simulationSmoke")<0)return;
            int log=Array.IndexOf(args,"-logFile");
            string folder=log>=0 && log+1<args.Length ? Path.GetDirectoryName(Path.GetFullPath(args[log+1])) : Application.temporaryCachePath;
            if(fight>=0)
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
            else StartCoroutine(RunSimulationSmoke(deploymentOnly?ExerciseDeployment():ExerciseSimulation(folder)));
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
        IEnumerator ExerciseDeployment()
        {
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
                double start=Time.realtimeSinceStartupAsDouble;
                SimulationCheck(orderResults.Count==0,"Orders leaked from previous deployment");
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
                double loadMs=(Time.realtimeSinceStartupAsDouble-start)*1000;
                // A saved shop preference can queue one order in CommitLocalView.
                // The desktop solo entry point advances exactly 1 ms in ashFinishSolo87
                // to initialize lane units. No regular 50 ms simulation tick may have run.
                const double soloInitialTime=0.001;
                bool shopSync=orderResults.Count==1 && orderResults.Peek().type=="autoEquip171";
                SimulationCheck(deployment==null && !frontTransition && loadingRoot==null && loadingArena==null &&
                    openingOperator==null && !openingOverlay && localView!=null &&
                    Math.Abs(localView.time-soloInitialTime)<1e-7 && (orderResults.Count==0 || shopSync) &&
                    Array.FindAll(localView.roster,u=>u.team=="A").Length==5 &&
                    Array.FindAll(localView.roster,u=>u.team=="E").Length==5 &&
                    Array.Exists(localView.units,u=>u.id==LocalId && u.team==side && u.hero==options.hero &&
                        u.Attributes.Available && u.Attributes.Attack>0 && u.Attributes.AttacksPerSecond>0) &&
                    !Array.Exists(localView.units,u=>u.team!=side && u.Attributes.Available),
                    "Invalid first interactive snapshot");
                var size=arenaCamera.orthographicSize;
                yield return null;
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
                if(shopSync)SimulationCheck(orderResults.Count==0 &&
                    Array.Exists(localView.units,u=>u.id==LocalId && u.autoEquip171==autoEquipWanted),
                    "Opening shop preference did not sync");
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
            options.summons=new[]{"flash","ignite"};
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
            // Follow the walk to the bridge even if the player normally pans manually.
            cameraPreference=0;
            StartSimulation("A");
            Unit Player()=>Array.Find(localView.units,u=>u.id==LocalId);
            var spawn=Player();
            bool moved=false,reachedBridge=false,cast=false,pose=false;
            float approachAt=0;
            int damage=0,peakUnits=0,longFrames=0;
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
                    // Check the actual click destination before following the wave.
                    // A different jungle route can shift the fight off the bridge.
                    if(!reachedBridge)
                    {
                        if(me.x*me.x+me.z*me.z>1.21f)continue;
                        reachedBridge=true;
                        Debug.Log($"SIMULATION_BRIDGE_PASS time={localView.time:F2} x={me.x:F2} z={me.z:F2}");
                    }
                    Unit target=null;
                    float nearest=24*24;
                    foreach(var u in localView.units)
                    {
                        if(!u.alive || u.team!="E" || (u.kind!="hero" && u.kind!="minion"))continue;
                        float d=(u.x-me.x)*(u.x-me.x)+(u.z-me.z)*(u.z-me.z);
                        if(d<nearest){nearest=d;target=u;}
                    }
                    if(target==null)continue;
                    if(nearest>=36)
                    {
                        if(localView.time>=approachAt)
                        {
                            LocalPoint(new Point{x=target.x,z=target.z},null);
                            approachAt=localView.time+.5f;
                        }
                        continue;
                    }
                    BattleHotkey("skill",0);
                    LocalPoint(new Point{x=target.x,z=target.z},target);
                    cast=true;
                }
                if(damage==0 && me.skillCd[0]>0)
                    foreach(var ev in localView.events)
                        if(ev.type=="hit" && ev.from==LocalId && ev.audioSlot==0 && ev.n>0){damage=(int)ev.n;break;}
            }
            float elapsed=Time.realtimeSinceStartup-started;
            SimulationCheck(localView!=null && localView.time>=61 && reachedBridge && pose && damage>0,
                $"Normal match timeout or no Q hit. bridge={reachedBridge} cast={cast} pose={pose} damage={damage}");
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
            // Aim inwards, away from the allied health plate above the E fountain.
            var area=DesktopBattleArea(out _);
            var world=new Vector3(second.x,0,second.z-2.5f);
            var cursor=battlefield.GroundScreen(area,world.x,world.z);
            SimulationCheck(battlefield.TryGroundPoint(area,cursor,out var ground) &&
                Mathf.Abs(ground.x-world.x)<.05f && Mathf.Abs(ground.z-world.z)<.05f,"E fountain ground pick");
            Unit picked=null;
            battlefield.TouchPoint(area,cursor,options.team,true,(_,unit)=>picked=unit);
            SimulationCheck(picked?.id==LocalId,"Flash setup must overlap the player, picked "+picked?.id);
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
            SimulationCheck(finale257!=null,"Missing core destruction cinematic");
            float resultDeadline=Time.realtimeSinceStartup+6;
            while(finale257!=null && Time.realtimeSinceStartup<resultDeadline)yield return null;
            SimulationCheck(finale257==null,"Core finale did not return to results");
            yield return new WaitForSecondsRealtime(.2f);
            SimulationCheck(complete==localView && localMatch.Step(5).time==complete.time,"Match advanced after victory");
            Debug.Log("SIMULATION_END_PASS final attack, both perspectives, frozen clock");
            ExitBattle();
            Debug.Log("SIMULATION_PASS 5v5 movement, Q animation and damage, cleanup, opposite team rematch");
        }

        void CaptureSimulation(string path,bool crystal=false)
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
                if(crystal)finale257.Paint(interfaceFont,false);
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
