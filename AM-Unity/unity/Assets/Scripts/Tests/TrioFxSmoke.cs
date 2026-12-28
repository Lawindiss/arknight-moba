#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Stopwatch = System.Diagnostics.Stopwatch;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Dedicated, isolated test VM. Fixed staging only, no fabricated
        // snapshots, no injected VFX events and no user progress or settings.
        IEnumerator ExerciseTrioFx(string folder)
        {
            float until=Time.realtimeSinceStartup+60;
            while(!frontReady && loadFailure==null && Time.realtimeSinceStartup<until)yield return null;
            SimulationCheck(frontReady && localMatch==null,"Trio FX terminal "+loadFailure);
            Directory.CreateDirectory(folder);
            using var match=new EmbeddedMatch();
            var call=typeof(EmbeddedMatch).GetMethod("Call",BindingFlags.NonPublic|BindingFlags.Instance);
            void Eval(string body) => call.Invoke(match,new object[]{null,"(()=>{"+body+";return 'ok'})()"});
            void Order(int slot,string recipient="other")
            {
                Eval("const result=("+TrioCommand+")("+slot+",'"+recipient+"');if(result!=='ok')throw Error('trio order '+result)");
            }
            var cam=new GameObject("Trio combat review").AddComponent<Camera>();
            cam.enabled=false;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.farClipPlane=1000;
            bool gameplay=Array.IndexOf(Environment.GetCommandLineArgs(),"-trioGameplaySize")>=0;
            var target=RenderTexture.GetTemporary(gameplay?1920:1600,gameplay?1080:900,24,RenderTextureFormat.ARGB32);
            var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            cam.targetTexture=target;
            using var log=new StreamWriter(Path.Combine(folder,"trio.csv"));
            using var events=new StreamWriter(Path.Combine(folder,"trio-events.csv"));
            log.WriteLine("capture,tick,time,sourceX,sourceZ,sourceHp,targetHp,meshes,redDetailVertices,materials");
            events.WriteLine("case,tick,id,time,event,phase,from,to,n");
            var args=Environment.GetCommandLineArgs();
            // R intentionally uses three SpriteRenderer actors, not a cast quad.
            // Run separately from R+Q so later sword waves cannot hide a missing spawn.
            bool solo=Array.IndexOf(args,"-theresisSolo21")>=0;
            using var shades=solo?new StreamWriter(Path.Combine(folder,"theresis-shades.csv")):null;
            shades?.WriteLine("capture,tick,time,liveClones,activeSprites,skillMeshes,id_row_frame_order");
            bool alternate=Array.IndexOf(args,"-trioAlternate")>=0;
            bool left=Array.IndexOf(args,"-trioLeft")>=0;
            bool down=Array.IndexOf(args,"-trioDown")>=0;
            SimulationCheck(!(left && down) && !(alternate && (left || down)),"Conflicting trio directions");
            string shade=left?"left":down?"down":alternate?"up":"right";
            using var textureLog=new StreamWriter(Path.Combine(folder,"textures.csv"));
            textureLog.WriteLine("case,texture,width,height,format,runtimeBytes,instance");
            using var timings=new StreamWriter(Path.Combine(folder,"trio-timings.csv"));
            timings.WriteLine("case,tick,prepareMs,stepMs,syncMs");
            var timer=new Stopwatch();
            var bound=new HashSet<Texture2D>();
            Debug.Log($"TRIO_VIEW target={target.width}x{target.height} gameplayScale={gameplay} alternate={alternate} shade={shade} friendlyOrb={down}");
            int captures=0;
            var cases=new (string hero,int slot,int[] frames)[]{
                ("theresis",-1,new[]{4,5,7}),
                ("theresis",0,new[]{4,10,12,15,17}),
                ("theresis",2,new[]{3,9,15,17,21}),
                ("duke234",-1,new[]{5,6,9}),
                ("duke234",0,new[]{4,11,32,42}),
                ("duke234",1,new[]{1,3,5,8}),
                ("duke234",2,new[]{5,8,9,11}),
                ("ulpian",-1,new[]{3,4,6}),
                ("ulpian",0,new[]{1,2,4,7}),
                ("ulpian",1,new[]{4,7,11,14}),
                ("ulpian",2,new[]{1,3,9,17,19}),
                ("theresis",1,new[]{2,4,20,26,29,33,37})
            };
            if(solo)cases=new[]{("theresis",2,new[]{1,3,9,15,19,21,40,295,325})};
            try
            {
                foreach(bool forest in new[]{false,true})
                {
                    if(solo && forest)continue;
                    var data=match.Begin(new MatchOptions{map=forest?"sanctuary-forest-185":"prts-duel149h",hero="chen",team="A",record=false});
                    using var field=new Battlefield(cam,data,Texture2D.whiteTexture);
                    field.Viewport(new Rect(0,0,1,1));
                    field.ConfigurePlayerCamera(false);
                    foreach(var (hero,slot,frames) in cases)
                    {
                        if((hero=="theresis" && slot==1)!=forest)continue;
                        string key=hero+"-"+"AQER"[slot+1];
                        Eval("const hero='"+hero+"',slot="+slot+";("+TrioScene+")("+(down?"true":"false")+")");
                        field.ResetPresentation();
                        if(alternate && !forest && hero=="theresis")
                            Eval(slot==2 ? "for(const h of battle.players)[h.x,h.z]=[-h.z,h.x]" :
                                "for(const h of battle.players){h.x=-h.x;h.face=-h.face}");
                        if(hero=="theresis" && slot==2 && (left || down))
                            Eval(left ? "for(const h of battle.players){h.x=-h.x;h.face=-h.face}" :
                                "for(const h of battle.players)[h.x,h.z]=[h.z,-h.x]");
                        var view=match.Step(0);
                        Unit Local()=>Array.Find(view.units,u=>u.id=="local");
                        Unit Other()=>Array.Find(view.units,u=>u.id=="other");
                        SimulationCheck(Local()?.hero==hero && Other()?.hero=="chen","Trio seats "+key);
                        // Main-thread calls only, excluding camera capture, readback and waits.
                        bound.Clear();
                        timer.Restart();
                        field.PrepareOpeningCues(hero);
                        field.PrepareCamera(view,"local");
                        field.Sync(view,"A","local");
                        timer.Stop();
                        timings.WriteLine(FormattableString.Invariant($"{key},-1,{timer.Elapsed.TotalMilliseconds:F4},,"));
                        // Do not advance the match clock while Unity streams the public clips.
                        yield return null;
                        yield return null;
                        int active=0,last=0,damage=0;
                        var counts=new Dictionary<string,int>();
                        int Count(string tag)=>counts.TryGetValue(tag,out var n)?n:0;
                        void Capture(string label,int tick)
                        {
                            field.AnimateOperators(view.time+.012f);
                            int rendered=field.EffectSamples254(out var textures);
                            if(tick>=0 && (rendered>0 || field.RedDetailVertices>0))active++;
                            if(hero=="duke234" && slot<0 && tick==5)
                                SimulationCheck(rendered==1 && textures.Contains("CourtPresenter"),"Duplicate or missing blood blade");
                            if(solo)
                            {
                                int visible=field.ShadeSprites21(out int live,out string poses);
                                int expected=tick>=0 && tick<300 ? 3 : 0;
                                shades.WriteLine(FormattableString.Invariant($"{label},{tick},{view.time:F3},{live},{visible},{rendered},{poses}"));
                                shades.Flush();
                                SimulationCheck(live==expected && visible==expected,"R clone lifecycle "+label+" "+poses);
                            }
                            if(hero=="theresis" && slot==2 && tick==17)
                                SimulationCheck(Array.FindAll(textures.Split(' '),name=>name=="shade-wave-"+shade).Length==3,
                                    "Incorrect clone wave count or direction "+shade);
                            if(forest && (tick==29 || tick==33))
                            {
                                // e-orb-buff must not count as the projectile e-orb.
                                var names=textures.Split(' ');
                                SimulationCheck(Array.IndexOf(names,"e-shield")>=0 && (Array.IndexOf(names,"e-orb")>=0)==(tick==29),
                                    "Shield and orb lifetime");
                                SimulationCheck((Array.IndexOf(names,"e-orb-buff")>=0)==(down && tick==33),"Ally-only orb buff");
                                if(down && tick==33)
                                {
                                    var ally=Array.Find(view.units,u=>u.id=="orbTarget");
                                    SimulationCheck(ally!=null && ally.team==Local().team && ally.hp==ally.maxHp && ally.mp==ally.maxMp,
                                        "Ally heal and resource restore");
                                    Debug.Log($"TRIO_ORB_AID_PASS target={ally.id} hp={ally.hp} mp={ally.mp}");
                                }
                            }
                            if(tick<0)SimulationCheck(rendered==0 && field.RedDetailVertices==0,"Lingering trio effect "+label);
                            if(hero=="duke234" && ((slot==0 && tick==11) || (slot==1 && tick==3)))
                                SimulationCheck(field.RedDetailVertices>0,"Missing court detail "+label);
                            float size=forest?9.4f:hero=="duke234" && slot==1?11.5f:
                                hero=="theresis" && slot>=0?10.3f:slot<0?6.5f:7.2f;
                            // 16:9 player scale with HUD (31 * .82), without HUD pixels.
                            field.TrioCamera(gameplay?25.42f:size,forest?-1:0,forest?4:0);
                            if(tick>=0)field.CollectTrioTextures(bound);
                            var previous=RenderTexture.active;
                            try
                            {
                                cam.Render(); RenderTexture.active=target;
                                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);
                                image.Apply(false,false);
                                File.WriteAllBytes(Path.Combine(folder,label+".png"),image.EncodeToPNG());
                            }
                            finally {RenderTexture.active=previous;}
                            var me=Local();
                            log.WriteLine(FormattableString.Invariant($"{label},{tick},{view.time:F3},{me?.x},{me?.z},{me?.hp},{Other()?.hp},{rendered},{field.RedDetailVertices},{textures.Trim()}"));
                            captures++;
                        }
                        Order(slot);
                        for(int j=0;j<=frames[frames.Length-1];j++)
                        {
                            if(forest && j==5)Order(0);
                            if(forest && j==24)Order(1,"orbTarget");
                            if(!solo && hero=="theresis" && slot==2 && j==6)Order(0);
                            if(hero=="ulpian" && slot==1 && j==8)Order(-1);
                            if(hero=="ulpian" && slot==2 && j==16)Order(2);
                            timer.Restart();
                            view=match.Step(j==0?0:1);
                            timer.Stop();
                            double stepMs=timer.Elapsed.TotalMilliseconds;
                            foreach(var e in view.events??Array.Empty<CombatEvent>())
                            {
                                if(e.id<=last)continue;
                                last=e.id;
                                if(e.type=="hit" && e.n>0)damage++;
                                string phase=string.IsNullOrEmpty(e.phase)?e.action:e.phase;
                                string tag=e.type+"/"+phase;
                                counts[tag]=Count(tag)+1;
                                events.WriteLine(FormattableString.Invariant($"{key},{j},{e.id},{e.time:F3},{e.type},{phase},{e.from},{e.to},{e.n}"));
                            }
                            if(hero=="ulpian" && slot==2 && (j==1 || j==17))
                                SimulationCheck(Local().ulpianR==(j==1?2:1),"Anchor projection");
                            timer.Restart();
                            field.Sync(view,"A","local");
                            timer.Stop();
                            timings.WriteLine(FormattableString.Invariant($"{key},{j},,{stepMs:F4},{timer.Elapsed.TotalMilliseconds:F4}"));
                            if(Array.IndexOf(frames,j)<0)continue;
                            yield return null;
                            Capture(key+"-"+j.ToString("D2"),j);
                        }
                        if(solo)
                        {
                            SimulationCheck(Count("theresisR/cloneSpawn")==3 && Count("theresisQ/launch")==0,
                                "R must spawn three clones without follow-up Q");
                        }
                        else SimulationCheck(damage>0,key+" no damage");
                        if(forest)SimulationCheck(Count("theresisE/orbLaunch")==1 && Count("theresisE/orbHit")==1,"Orb lifecycle");
                        if(!solo && hero=="theresis" && slot>=0)
                        {
                            int expected=slot==2?4:1;
                            SimulationCheck(Count("theresisQ/launch")==expected && Count("theresisQ/hit")==expected,key+" Q count");
                        }
                        if(hero=="duke234" && slot==1)SimulationCheck(Count("duke234/spawn")==3,"E summon count");
                        if(hero=="duke234" && slot==2)SimulationCheck(Count("duke234/rHit")==1,"R hit");
                        if(!solo)SimulationCheck(active>0,"No active effect "+key);
                        // Per-object runtime size for textures bound in the sampled frames.
                        foreach(var tex in bound)
                            if(tex)textureLog.WriteLine(FormattableString.Invariant($"{key},{tex.name},{tex.width},{tex.height},{tex.format},{UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(tex)},{tex.GetInstanceID()}"));
                        bound.Clear();
                        // Advance the real core beyond this cast's lifetime, including
                        // eight-second shields. Other independent events may still play.
                        view=match.Step(200);
                        field.Sync(view,"A","local");
                        Capture(key+"-late",-1);
                        field.ResetPresentation();
                        SimulationCheck(field.RedDetailVertices==0 && field.EffectSamples254(out _)==0,"Stale pooled mesh after reset "+key);
                        log.Flush();events.Flush();
                        Debug.Log($"TRIO_CASE_PASS {key} active={active} events={last} reset=ok");
                        yield return null;
                    }
                }
            }
            finally
            {
                cam.targetTexture=null;
                RenderTexture.ReleaseTemporary(target);
                Destroy(image);
                Destroy(cam.gameObject);
            }
            if(solo)Debug.Log($"THERESIS_SOLO21_PASS captures={captures} clones=3 isolatedQ=0 cleanup=ok");
            Debug.Log($"TRIO_FX_PASS cases={cases.Length} captures={captures} embedded=1");
        }
        const string TrioCommand=@"(i,target='other')=>{
 const m=battle,p=m.players.find(v=>v.id==='local'),u=m.players.find(v=>v.id===target);
 return i<0?(m.attack(p,u)?'ok':'bad attack'):ashOrder({type:'skill',i,p:{x:u.x,z:u.z,target:u.id},target:u.id})
}";
        const string TrioScene=@"(friendlyOrb=false) => {
const forest=hero==='theresis' && slot===1;
ashBegin({map:forest?'sanctuary-forest-185':'prts-duel149h',team:'A',seats:[
{id:'local',hero,team:'A',theresisTrialUnlocked:true,dukeTrialUnlocked:true,summons:['flash','ignite']},
{id:'other',hero:'chen',team:'E',summons:['flash','heal']},...(forest?[{id:'orbTarget',hero:'eyja',team:friendlyOrb?'A':'E',summons:['flash','ignite']}]:[])]});
const m=battle; m.t=20; m.wave=1e9; m.init23=true; m.ai=()=>{};
const p=m.players.find(v=>v.id==='local'),u=m.players.find(v=>v.id==='other'),v=forest?m.players.find(x=>x.id==='orbTarget'):null;
const reach=slot<0?(hero==='duke234'?8:2.5):hero==='duke234'?(slot===1?4:slot===2?13:8):hero==='theresis'?(slot===1?4:10):slot===1?2.2:9;
for(const [j,h] of [p,u,v].entries()){
 if(!h)continue;
 Object.assign(h,{x:j===2?-2:j?reach/2:-reach/2,z:j===2?9:j?.90:-.90,bot:false,connected:true,level:18,skillLv:[5,5,3],passiveLv:5,points:0,face:j?-1:1});
 m.stats(h);h.hp=h.maxHp;h.mp=h.maxMp;
}
if(hero==='duke234' && slot===2)u.hp=910;
if(forest)u.hp=1;
if(forest && friendlyOrb){v.hp-=450;v.mp-=150;}
if(hero==='ulpian'&&slot===1)p.hp-=600;
for(const h of m.units)if(h.kind==='tower')h.cd=100;
m.events.length=0;return 'ok'
}";
    }
    public sealed partial class Battlefield
    {
        internal void CollectTrioTextures(HashSet<Texture2D> found)
        {
            var block=new MaterialPropertyBlock();
            foreach(var item in scene.GetComponentsInChildren<MeshRenderer>())
            {
                if(!item.enabled || !item.sharedMaterial)continue;
                if(item.name=="Skill effect" || item.name=="Viviana effect")
                {
                    item.GetPropertyBlock(block);
                    if(block.GetTexture("_MainTex") is Texture2D texture)found.Add(texture);
                }
                else if(item.name=="Red Court | E")
                {
                    var ink=item.sharedMaterial;
                    if(ink.HasProperty("_Flow") && ink.GetTexture("_Flow") is Texture2D flow)found.Add(flow);
                    if(ink.HasProperty("_Bloom") && ink.GetTexture("_Bloom") is Texture2D bloom)found.Add(bloom);
                }
            }
        }

        internal void TrioCamera(float size,float x,float z)
        {
            var t=camera.transform;
            var center=new Vector3(x,Height(x,z),z)+t.up*1.64f;
            t.position+=Vector3.ProjectOnPlane(center-t.position,t.forward);
            camera.orthographicSize=size;
        }
    }
}
#endif
