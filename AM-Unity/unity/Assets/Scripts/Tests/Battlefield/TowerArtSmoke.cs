#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        void CheckTowerArtSmokeArgs()
        {
            var args=Environment.GetCommandLineArgs();
            int index=Array.IndexOf(args,"-towerArtSmoke");
            if(index<0)return;
            if(index+1>=args.Length || args[index+1].StartsWith("-",StringComparison.Ordinal))
            { FailSmoke("-towerArtSmoke requires an output folder");return; }
            StartCoroutine(RunSimulationSmoke(ExerciseTowerArt(args[index+1])));
        }

        IEnumerator ExerciseTowerArt(string output)
        {
            float until=Time.realtimeSinceStartup+60;
            while(!frontReady && loadFailure==null && Time.realtimeSinceStartup<until)yield return null;
            SimulationCheck(frontReady && localMatch==null,"Tower review startup "+loadFailure);
            Directory.CreateDirectory(output);
            using var csv=new StreamWriter(Path.Combine(output,"towers.csv"));
            csv.WriteLine("capture,id,team,x,z,baseX,baseY,ortho,activeMeshes,height,hover,alive,pool");
            foreach(string name in new[]{"tide","duel","court"})
            {
                using var match=new EmbeddedMatch();
                bool court=name=="court";
                var data=match.Begin(new MatchOptions{
                    map=name=="tide"?"sanctuary-forest-185":"prts-duel149h",
                    hero="chen",team="A",grandSanctuary=true,trial=court,dukeTrial=court,record=false
                });
                var view=match.Step(0);
                SimulationCheck(name=="tide"?data.Tideworks:data.id=="prts-duel149h","Tower map "+data.id);
                var cam=new GameObject("Tower art review").AddComponent<Camera>();
                cam.enabled=false;
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.farClipPlane=1000;
                var target=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32);
                var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                cam.targetTexture=target;
                try
                {
                    using var field=new Battlefield(cam,data,Texture2D.whiteTexture);
                    field.Viewport(new Rect(0,0,1,1),62f/1080);
                    field.ConfigurePlayerCamera(false);
                    field.PrepareCamera(view,"local");
                    field.Sync(view,"A","local");
                    yield return null;
                    foreach(string team in new[]{"A","E"})
                    {
                        var unit=Array.Find(view.units,u=>u.kind=="tower" && u.team==team && u.alive && !u.protectedObjective);
                        SimulationCheck(unit!=null,"No attackable tower "+name+" "+team);
                        SimulationCheck(unit.dukePool234==(court && team=="E"),"Pool selection "+name+" "+team);
                        string label=name+"-"+team;
                        field.LookAtGround(unit.x,unit.z);
                        if(team=="E")field.TowerCapture(unit,output,label+"-player-vision",image,csv,false);
                        // Change the detached view only; never issue orders or write progress.
                        var vision=view.vision;
                        view.vision=null;
                        view.time+=.25f;
                        field.Sync(view,"A","local");
                        field.LookAtGround(unit.x,unit.z);
                        field.ToggleTowerArtPreview(false);
                        field.TowerCapture(unit,output,label+"-before",image,csv,true);
                        field.ToggleTowerArtPreview(true);
                        field.TowerCapture(unit,output,label+"-after",image,csv,true);
                        field.TowerHoverCheck(unit,image);
                        field.TowerCapture(unit,output,label+"-hover",image,csv,false);
                        field.ClearHover();
                        var hp=unit.hp;
                        unit.alive=false;
                        unit.hp=0;
                        view.time+=.25f;
                        field.Sync(view,"A","local");
                        field.LookAtGround(unit.x,unit.z);
                        field.TowerCapture(unit,output,label+"-ruin",image,csv,true);
                        unit.alive=true;
                        unit.hp=hp;
                        view.vision=vision;
                        view.time+=.25f;
                        field.Sync(view,"A","local");
                        field.TowerStateCheck(unit);
                        csv.Flush();
                        yield return null;
                    }
                    if(name=="duel")
                        foreach(var frame in ExerciseTowerFire(match,field,image,Path.Combine(output,"action")))
                            yield return frame;
                }
                finally
                {
                    cam.targetTexture=null;
                    RenderTexture.ReleaseTemporary(target);
                    Destroy(image);
                    Destroy(cam.gameObject);
                }
                yield return null;
            }
            Debug.Log("TOWER_ART_PASS "+output);
        }

        IEnumerable ExerciseTowerFire(EmbeddedMatch match,Battlefield field,Texture2D image,string folder)
        {
            Directory.CreateDirectory(folder);
            using var frames=new StreamWriter(Path.Combine(folder,"frames.csv"));
            frames.WriteLine("capture,id,team,x,z,baseX,baseY,ortho,activeMeshes,height,hover,alive,pool");
            using var ticks=new StreamWriter(Path.Combine(folder,"ticks.csv"));
            ticks.WriteLine("tick,time,x,z,hp,attackId,hitId,shots,hits,capture");
            // As in FrontEndSmoke, the fixture controls only the local player's position.
            // The embedded core handles acquisition, cooldown, flight and damage.
            var call=typeof(EmbeddedMatch).GetMethod("Call",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            void Place(string position)
            {
                call.Invoke(match,new object[]{null,
                    "(()=>{const p=battle.players.find(u=>u.id==='local'),t=battle.units.find(u=>u.id==='towerE0');"+
                    position+";p.dest=p.path=p.target=null;p.input={x:0,z:0};return 'ok'})()"});
            }
            var live=match.Step(130); // 6.5 seconds, outside the spawn lock.
            var tower=Array.Find(live.units,u=>u.id=="towerE0");
            float hp=Array.Find(live.units,u=>u.id=="local").hp;
            void Show(string label)
            {
                tower=Array.Find(live.units,u=>u.id=="towerE0");
                live.vision=null; // Preserve visibility for the return-to-idle close-up.
                field.Sync(live,"A","local");
                field.LookAtGround(tower.x,tower.z);
                if(label!=null)
                {
                    field.CheckGuardianPose(tower,label);
                    field.TowerCapture(tower,folder,label,image,frames,true);
                }
            }
            Show("idle");
            yield return null;
            int shots=0,hits=0,lastShot=-100,lastEvent=0;
            for(int i=0;i<=72;i++)
            {
                if(i==0)Place("p.x=t.x-8;p.z=t.z-8");
                if(i==15)Place("p.x=t.x-10;p.z=t.z-2");
                if(i==32)Place("p.x=p.z=0");
                live=match.Step(1);
                var me=Array.Find(live.units,u=>u.id=="local");
                int attack=0,hit=0;
                foreach(var e in live.events??Array.Empty<CombatEvent>())
                {
                    if(e.id<=lastEvent || e.from!=tower.id || e.to!="local")continue;
                    if(e.type=="attack")
                    {
                        SimulationCheck(shots==hits && shots<2 && i<32,"Unexpected tower launch "+e.id);
                        lastEvent=attack=e.id;
                        shots++;lastShot=i;
                    }
                    if(e.type=="hit" && e.n>0)
                    {
                        SimulationCheck(shots==hits+1 && i>lastShot && me.hp<hp,"Tower impact without flight or HP loss");
                        lastEvent=hit=e.id;
                        hits++;
                    }
                }
                string label=null;
                if(i-lastShot<=2)label="shot-"+shots+"-"+new[]{"000","050","100"}[i-lastShot];
                if(hit!=0)label="hit-"+hits;
                if(i==72)label="reset-2000";
                Show(label);
                ticks.WriteLine(FormattableString.Invariant($"{i},{live.time:F3},{me.x:F3},{me.z:F3},{me.hp},{attack},{hit},{shots},{hits},{label}"));
                hp=me.hp;
                yield return null;
            }
            SimulationCheck(shots==2 && hits==2,"Tower dual launch and impact");
            Debug.Log($"TOWER_FIRE_PASS shots={shots} hits={hits} hp={hp} resetSeconds=2");
        }
    }

    public sealed partial class Battlefield
    {
        internal void CheckGuardianPose(Unit u,string label)
        {
            var w=spireSites[actors[u.id].root].guard;
            var parms=new MaterialPropertyBlock();
            w.armour.GetPropertyBlock(parms);
            var kick=parms.GetVector(GunFire);
            var pose=parms.GetVector(ArmPose);
            bool idle=label=="idle" || label=="reset-2000";
            if(idle==w.moving || (idle && (kick!=Vector4.zero || Mathf.Abs(Mathf.DeltaAngle(w.heading,w.idle))>.01f)))
                throw new InvalidOperationException("Guardian rest "+label);
            if(label.StartsWith("shot-",StringComparison.Ordinal))
            {
                var mark=actors["local"].unit;
                var aim=new Vector3(mark.x-u.x,0,mark.z-u.z).normalized;
                if(Vector3.Dot(-w.mount.forward,aim)<.98f || w.hand!=(label[5]-'1') ||
                   kick[w.hand]<=.01f || kick[1-w.hand]!=0 || pose.y<.85f)
                    throw new InvalidOperationException("Guardian launch "+label+" "+kick);
            }
            if(label.StartsWith("hit-",StringComparison.Ordinal) && (kick.x>.01f || kick.y>.01f))
                throw new InvalidOperationException("Guardian duplicate fire "+label);
            Debug.Log($"GUARDIAN_POSE {label} yaw={w.heading:F1} armAndRotor={pose} muzzle={kick}");
        }

        internal void TowerStateCheck(Unit unit)
        {
            var actor=actors[unit.id];
            if(!spireSites.TryGetValue(actor.root,out var site) ||
                (!unit.dukePool234 && (site.guard==null || !site.guard.armour.enabled)) ||
                (unit.dukePool234 && site.guard!=null))throw new InvalidOperationException("Guardian assignment "+unit.id);
            if(!actor.root.activeInHierarchy || actor.standing==null || actor.ruin==null ||
                actor.standing.activeInHierarchy!=unit.alive || actor.ruin.activeInHierarchy==unit.alive)
                throw new InvalidOperationException("Tower life state "+unit.id+" "+unit.alive);
        }

        internal void TowerHoverCheck(Unit unit,Texture2D image)
        {
            TowerStateCheck(unit);
            var area=new Rect(0,0,image.width,image.height);
            var pointer=ActorPoint(area,actors[unit.id],.5f);
            HoverEnemy(area,pointer,unit.team=="A"?"E":"A");
            if(!highlightedStructure || HoveredEnemy!=unit.id)throw new InvalidOperationException("Tower selection "+unit.id+" got "+HoveredEnemy);
        }

        internal void TowerCapture(Unit unit,string output,string label,Texture2D image,StreamWriter csv,bool detail)
        {
            if(!label.EndsWith("-before",StringComparison.Ordinal))TowerStateCheck(unit);
            var actor=actors[unit.id];
            var basePoint=actor.root.transform.position;
            if(Mathf.Abs(basePoint.x-unit.x)>.01f || Mathf.Abs(basePoint.z-unit.z)>.01f)
                throw new InvalidOperationException("Tower position "+unit.id);
            var position=camera.transform.position;
            float size=camera.orthographicSize;
            var prior=RenderTexture.active;
            var area=new Rect(0,0,image.width,image.height);
            if(!unit.alive && PickTarget(area,ActorPoint(area,actor,.5f),unit.team=="A"?"E":"A",false,true)?.id==unit.id)
                throw new InvalidOperationException("Destroyed tower still selectable "+unit.id);
            void Save(string key)
            {
                camera.Render();
                RenderTexture.active=camera.targetTexture;
                image.ReadPixels(area,0,0,false);
                image.Apply(false,false);
                File.WriteAllBytes(Path.Combine(output,key+".png"),image.EncodeToPNG());
                var anchor=ActorPoint(area,actor,0);
                var meshes=actor.root.GetComponentsInChildren<MeshRenderer>();
                int count=Array.FindAll(meshes,m=>m.enabled && m.sharedMaterial!=null).Length;
                csv.WriteLine(FormattableString.Invariant($"{key},{unit.id},{unit.team},{unit.x},{unit.z},{anchor.x:F1},{anchor.y:F1},{camera.orthographicSize:F2},{count},{actor.towerHeight:F2},{HoveredEnemy},{unit.alive},{unit.dukePool234}"));
            }
            try
            {
                Save(label);
                if(detail)
                {
                    // Fixed framing independent of replacement mesh bounds.
                    var center=basePoint+camera.transform.up*2.7f;
                    var delta=center-position;
                    camera.transform.position=position+Vector3.ProjectOnPlane(delta,camera.transform.forward);
                    camera.orthographicSize=label.StartsWith("shot-",StringComparison.Ordinal)?7.5f:6f;
                    Save(label+"-detail");
                }
            }
            finally
            {
                RenderTexture.active=prior;
                camera.orthographicSize=size;
                camera.transform.position=position;
            }
        }
    }
}
#endif
