#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // UNITY-MIG-17-R3. Stage two seats in an isolated match. All windups,
        // impacts and recasts are produced by the same core used for play.
        IEnumerator ExerciseFourFx17(string folder)
        {
            float until=Time.realtimeSinceStartup+60;
            while(!frontReady && loadFailure==null && Time.realtimeSinceStartup<until)yield return null;
            SimulationCheck(frontReady && localMatch==null,"Four FX terminal "+loadFailure);
            Directory.CreateDirectory(folder);
            var args=Environment.GetCommandLineArgs();
            bool reverse=Array.IndexOf(args,"-fourFxReverse")>=0;
            bool gameplay=Array.IndexOf(args,"-fourFxGameplaySize")>=0;
            // Exercise the other cosmetic variant on a separate set of snapshots.
            // Only display event sequence numbers change, not the match input.
            bool alternate=Array.IndexOf(args,"-fourFxAlternate19")>=0;
            // UNITY-MIG-20-R3. Keep the original 18-case capture schedule unchanged
            // unless a focused R probe is explicitly selected.
            bool holdFog=Array.IndexOf(args,"-fogHold20")>=0;
            bool focusFog=holdFog || Array.IndexOf(args,"-fogOnly20")>=0;
            bool legacyFog=Array.IndexOf(args,"-legacyFog19")>=0;
            using var match=new EmbeddedMatch();
            var call=typeof(EmbeddedMatch).GetMethod("Call",BindingFlags.NonPublic|BindingFlags.Instance);
            void Eval(string body) => call.Invoke(match,new object[]{null,"(()=>{"+body+";return 'ok'})()"});
            void Order(int slot,bool incoming=false) =>
                Eval("const result=("+FourOrder17+")("+slot+","+(incoming?"true":"false")+");if(result!=='ok')throw Error('four order '+result)");
            var data=match.Begin(new MatchOptions{map="prts-duel149h",hero="chen",team="A",record=false});
            using var log=new StreamWriter(Path.Combine(folder,"four.csv"));
            using var events=new StreamWriter(Path.Combine(folder,"four-events.csv"));
            using var meshes=new StreamWriter(Path.Combine(folder,"four-meshes.csv"));
            log.WriteLine("capture,tick,time,sourceX,sourceZ,targetX,targetZ,sourceHp,targetHp,meshes,materials");
            events.WriteLine("case,tick,id,time,event,phase,from,to,n,x,z,tx,tz,dirX,dirZ");
            meshes.WriteLine("capture,texture,width,height,centerX,centerY,centerZ,sizeX,sizeY,sizeZ,screenX,screenY");
            var cases=new (string hero,int slot,float size,int[] frames)[]{
                ("qiubai",-1,6.5f,new[]{5,6,8}),
                ("qiubai",0,8.5f,new[]{1,3,5,8}),
                ("qiubai",1,8.5f,new[]{1,3,5,8}),
                ("qiubai",2,11.5f,new[]{2,7,11,201,205}),
                ("hellagur",-1,6.5f,new[]{3,4,6}),
                ("hellagur",0,7,new[]{1,4,6,8}),
                ("hellagur",1,7,new[]{2,6,8,13}),
                ("hellagur",2,8,new[]{2,5,8,11,14}),
                ("chongyue",-1,6.5f,new[]{4,5,7}),
                ("chongyue",0,6.5f,new[]{1,3,5,8}),
                ("chongyue",1,8,new[]{1,4,9,11}),
                ("chongyue",2,8,new[]{2,7,10,13,15}),
                ("chongyue",3,7,new[]{1,4,9,17,20}),
                ("crownslayer",-1,6.5f,new[]{4,5,7}),
                ("crownslayer",0,7,new[]{2,5,11,19,22}),
                ("crownslayer",1,8,new[]{1,3,5,8}),
                ("crownslayer",2,12,new[]{2,11,18,31,35}),
                ("crownslayer",3,7,new[]{1,3,5,8})
            };
            if(focusFog)
                cases=new[]{("crownslayer",2,12f,holdFog
                    ? new[]{2,9,10,11,18,29,40,60,80,109,110,111,120}
                    : new[]{2,10,11,14,18,22,29,30,31,32,33,34,35})};
            var cam=new GameObject("Four combat review").AddComponent<Camera>();
            cam.enabled=false;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.farClipPlane=1000;
            var target=RenderTexture.GetTemporary(gameplay?1920:1600,gameplay?1080:900,24,RenderTextureFormat.ARGB32);
            var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            cam.targetTexture=target;
            int captures=0;
            try
            {
                using var field=new Battlefield(cam,data,Texture2D.whiteTexture);
                field.Viewport(new Rect(0,0,1,1));
                field.ConfigurePlayerCamera(false);
                foreach(var (hero,slot,size,frames) in cases)
                {
                    string key=hero+"-"+"AQERC"[slot+1];
                    Eval("("+FourScene17+")('"+hero+"',"+slot+","+(reverse?-1:1)+")");
                    field.ResetPresentation();
                    var view=match.Step(0);
                    Unit Local()=>Array.Find(view.units,u=>u.id=="local");
                    Unit Other()=>Array.Find(view.units,u=>u.id=="other");
                    SimulationCheck(Local()?.hero==hero && Other()?.hero=="chen","Four seats "+key);
                    field.PrepareOpeningCues(hero);
                    field.PrepareCamera(view,"local");
                    field.Sync(view,"A","local");
                    yield return null;
                    yield return null;
                    int active=0,last=0,hits=0;
                    var phases=new Dictionary<string,int>();
                    int Count(string tag)=>phases.TryGetValue(tag,out var n)?n:0;
                    void Capture(string label,int tick,bool? witness=null)
                    {
                        field.AnimateOperators(view.time+.012f);
                        int rendered=field.EffectSamples254(out var textures);
                        if(focusFog)
                        {
                            // A concealed caster can be absent while the field is
                            // visible. The opposing snapshot then carries only a disc.
                            bool visible=Array.Exists(view.units,u=>u?.op250?.smoke?.r>0 ||
                                Array.Exists(u?.smokeAreas250??Array.Empty<FourMist254>(),m=>m?.r>0));
                            bool native=textures.Contains("crosly_skill_03_range");
                            bool old=textures.Contains("crownslayer-fog") || textures.Contains("crownslayer-veil") ||
                                textures.Contains("crownslayer-wisp");
                            if(witness.HasValue)
                                SimulationCheck(Local()==null && Other()!=null && visible==witness.Value,
                                    "Unexpected opponent visibility "+label);
                            // At the expiry boundary use the real snapshot, not a rounded clock.
                            else if(!holdFog || tick!=110)
                                SimulationCheck(visible==(tick>=10 && tick<(holdFog?110:30)),"Smoke timing "+label);
                            SimulationCheck(!visible ? !native && !old : legacyFog ? old && !native : native,
                                $"Smoke layers {label} visible={visible} legacy={legacyFog} {textures}");
                            Debug.Log($"FOG20_SAMPLE {label} visible={visible} native={native} old={old}");
                        }
                        if(tick>=0 && rendered>0)active++;
                        if(tick<0)SimulationCheck(rendered==0,"Lingering four effect "+label+" "+textures);
                        field.TrioCamera(gameplay?25.42f:size,0,0);
                        field.RecordFourMeshes17(label,meshes);
                        var previous=RenderTexture.active;
                        try
                        {
                            cam.Render(); RenderTexture.active=target;
                            image.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);
                            image.Apply(false,false);
                            File.WriteAllBytes(Path.Combine(folder,label+".png"),image.EncodeToPNG());
                        }
                        finally {RenderTexture.active=previous;}
                        var me=Local();var enemy=Other();
                        log.WriteLine(FormattableString.Invariant($"{label},{tick},{view.time:F3},{me?.x},{me?.z},{enemy?.x},{enemy?.z},{me?.hp},{enemy?.hp},{rendered},{textures.Trim()}"));
                        captures++;
                    }
                    Order(slot);
                    for(int j=0;j<=frames[frames.Length-1];j++)
                    {
                        if(hero=="qiubai" && slot==2 && j==4)Order(-1);
                        if(hero=="hellagur" && slot==1 && j==4)Order(-1,true);
                        if(hero=="crownslayer" && slot==0 && j==8)Order(-1);
                        if(hero=="crownslayer" && slot==0 && j==18)Order(0);
                        if(hero=="crownslayer" && slot==2 && j==30 && !holdFog)Order(2);
                        if(hero=="chongyue" && slot==3 && j==16)Order(3);
                        view=match.Step(j==0?0:1);
                        foreach(var e in view.events??Array.Empty<CombatEvent>())
                        {
                            if(alternate && hero!="qiubai")e.id++;
                            if(e.id<=last)continue;
                            last=e.id;
                            if(e.type=="hit" && e.n>0)hits++;
                            string phase=string.IsNullOrEmpty(e.phase)?e.action:e.phase;
                            if(e.type=="op250" && !string.IsNullOrEmpty(phase))phases[phase]=Count(phase)+1;
                            events.WriteLine(FormattableString.Invariant($"{key},{j},{e.id},{e.time:F3},{e.type},{phase},{e.from},{e.to},{e.n},{e.x},{e.z},{e.tx},{e.tz},{e.dirX},{e.dirZ}"));
                        }
                        field.Sync(view,"A","local");
                        if(Array.IndexOf(frames,j)<0)continue;
                        yield return null;
                        Capture(key+"-"+j.ToString("D2"),j);
                    }
                    if(holdFog)SimulationCheck(hits==0,key+" natural expiry caused a hit");
                    else if(key!="chongyue-C" && key!="hellagur-E")SimulationCheck(hits>0,key+" no hit");
                    if(key=="qiubai-E")SimulationCheck(Count("sheath")==1,key);
                    if(key=="qiubai-R")SimulationCheck(Count("snow")==1,key);
                    if(key=="hellagur-E")SimulationCheck(Count("block")==1,key);
                    if(key=="hellagur-R")SimulationCheck(Count("slash")==4,key);
                    if(key=="chongyue-E")SimulationCheck(Count("drop")==1,key);
                    if(key=="chongyue-R")SimulationCheck(Count("grab")==1 && Count("slam")==1,key);
                    if(key=="chongyue-C")SimulationCheck(Count("finish")==1,key);
                    if(key=="crownslayer-Q")SimulationCheck(Count("cut")==1,key);
                    if(key=="crownslayer-E")SimulationCheck(Count("land")==1,key);
                    if(key=="crownslayer-R")SimulationCheck(Count("smoke")==1 && Count("explode")==(holdFog?0:1),key);
                    SimulationCheck(active>0,"No active effect "+key);
                    view=match.Step(200);
                    field.Sync(view,"A","local");
                    Capture(key+"-late",-1);
                    field.ResetPresentation();
                    SimulationCheck(field.EffectSamples254(out _)==0,"Stale pooled mesh after reset "+key);
                    if(holdFog)
                    {
                        // Separate cast. Move only the witness out of sight and back,
                        // keeping the review camera fixed on the still-active cloud.
                        Eval("("+FourScene17+")('crownslayer',2,"+(reverse?-1:1)+")");
                        match.Step(0);
                        Order(2);
                        match.Step(60);
                        for(int i=0;i<3;i++)
                        {
                            if(i>0)
                            {
                                Eval("const u=battle.players.find(v=>v.id==='other');"+
                                    (i==1?"u.x=33;u.z=33":"u.x="+(reverse?"-2.5":"2.5")+";u.z=.45"));
                                match.Step(1);
                            }
                            view=JsonUtility.FromJson<Snapshot>(match.UnityTeamView("E"));
                            if(i==0)field.PrepareCamera(view,"other");
                            field.Sync(view,"E","other");
                            field.TrioCamera(gameplay?25.42f:size,0,0);
                            yield return null;
                            Capture(key+"-witness-"+i,60+i,i!=1);
                        }
                        field.ResetPresentation();
                        SimulationCheck(field.EffectSamples254(out _)==0,"Smoke survived opponent reset");
                    }
                    log.Flush();events.Flush();meshes.Flush();
                    Debug.Log($"FOUR_CASE_PASS {key} active={active} hits={hits} reset=ok");
                    yield return null;
                }
            }
            finally
            {
                cam.targetTexture=null;
                RenderTexture.ReleaseTemporary(target);
                Destroy(image);
                Destroy(cam.gameObject);
            }
            Debug.Log($"FOUR_FX_PASS cases={cases.Length} captures={captures} embedded=1 reverse={reverse} gameplay={gameplay}");
        }
        const string FourOrder17=@"(i,incoming=false) => {
 const m=battle,p=m.players.find(v=>v.id==='local'),u=m.players.find(v=>v.id==='other');
 if(incoming)return m.attack(u,p)?'ok':'bad counter';
 return i<0?(m.attack(p,u)?'ok':'bad attack'):ashOrder({type:'skill',i,slot:i,p:{x:u.x,z:u.z,target:u.id},x:u.x,z:u.z,target:u.id})
}";
        const string FourScene17=@"(hero,slot,facing) => {
 ashBegin({map:'prts-duel149h',team:'A',seats:[
 {id:'local',hero,team:'A',summons:['flash','ignite']},
 {id:'other',hero:'chen',team:'E',summons:['flash','heal']}]});
 const m=battle; m.t=20; m.wave=1e9; m.init23=true; m.ai=()=>{};
 const p=m.players.find(v=>v.id==='local'),u=m.players.find(v=>v.id==='other');
 const reach=({qiubai:[5,9,8,6],hellagur:[4,6,2.5,7],chongyue:[3,4,5,5,4],crownslayer:[3,3,7,5,6]})[hero][slot+1];
 for(const [j,h] of [p,u].entries()){
  Object.assign(h,{x:(j?1:-1)*facing*reach/2,z:j?.45:-.45,bot:false,connected:true,level:18,skillLv:[5,5,3],passiveLv:5,points:0,face:j?-facing:facing});
  m.stats(h);h.hp=h.maxHp;h.mp=h.maxMp;
 }
 if(hero==='hellagur' && slot===2)p.hp=Math.floor(p.hp*.45);
 for(const h of m.units)if(h.kind==='tower')h.cd=100;
 m.events.length=0;
}";
    }

    public sealed partial class Battlefield
    {
        internal void RecordFourMeshes17(string key,StreamWriter log)
        {
            var block=new MaterialPropertyBlock();
            foreach(var item in scene.GetComponentsInChildren<MeshRenderer>())
            {
                if(!item.enabled || !item.sharedMaterial || (item.name!="Skill effect" && item.name!="Viviana effect"))continue;
                item.GetPropertyBlock(block);
                var texture=block.GetTexture("_MainTex");
                var center=item.bounds.center;var size=item.bounds.size;
                var screen=camera.WorldToScreenPoint(center);
                log.WriteLine(FormattableString.Invariant($"{key},{texture?.name},{texture?.width},{texture?.height},{center.x},{center.y},{center.z},{size.x},{size.y},{size.z},{screen.x},{screen.y}"));
            }
        }
    }
}
#endif
