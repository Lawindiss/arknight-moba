#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using Clock = System.Diagnostics.Stopwatch;
namespace AshLan
{
    public sealed partial class LanClient
    {
        // Use the embedded rules to record one fight. Replaying its projections
        // isolates the cost of presentation from simulation and disk capture.
        IEnumerator ExerciseBurst16(string folder)
        {
            enabled=false;
            float until=Time.realtimeSinceStartup+60;
            while(!frontReady && loadFailure==null && Time.realtimeSinceStartup<until)yield return null;
            SimulationCheck(frontReady && localMatch==null,"burst setup "+loadFailure);
            options.training=options.trial=options.record=options.draft=false;
            options.map="sanctuary-forest-185";
            options.hero="theresis";
            options.team="A";
            using var vm=new EmbeddedMatch();
            var call=typeof(EmbeddedMatch).GetMethod("Call",BindingFlags.NonPublic|BindingFlags.Instance);
            void Eval(string body)=>call.Invoke(vm,new object[]{null,"(()=>{"+body+";return 'ok'})()"});
            var map=vm.Begin(new MatchOptions{map=options.map,hero="chen",team="A",record=false});
            // Keep the MIG-16 fixture intact. Swap four allies only for the opt-in comparison.
            bool four=Array.IndexOf(Environment.GetCommandLineArgs(),"-burstFour21")>=0;
            Eval("const four21="+(four?"true":"false")+";"+@"const names=['theresis','skadi','ulpian','eyja','chen','theresis','duke234','ulpian','eyja','chen'];
if(four21)names.splice(1,4,'crownslayer','qiubai','chongyue','hellagur');
ashBegin({map:'sanctuary-forest-185',team:'A',seats:names.map((hero,j)=>({hero,id:j?'h'+j:'local',name:hero,team:j<5?'A':'E',theresisTrialUnlocked:true,dukeTrialUnlocked:true,summons:['flash','ignite']}))});
const m=battle;m.t=20;m.wave=1e9;m.init23=true;m.ai=()=>{};
for(let j=0;j<10;j++){const h=m.players.find(p=>p.id===(j?'h'+j:'local')),side=j<5?-1:1;
if(j===6)m.out={x:h.x,z:h.z};Object.assign(h,{x:side*(j%5>=3?1.6:4.65),z:[0,5,-5,9,-9][j%5]+side*.4,bot:false,connected:true,level:18,skillLv:[5,5,3],passiveLv:5,points:0,face:-side});m.stats(h);h.hp=h.maxHp;h.mp=h.maxMp;}
for(const h of m.units)if(h.kind==='tower')h.cd=100;
m.events.length=0;");
            var start=vm.Step(0);
            Eval("Object.assign(battle.players.find(p=>p.id==='h6'),battle.out)");
            var hidden=vm.Step(0);
            Eval("Object.assign(battle.players.find(p=>p.id==='h6'),{x:4.65,z:5.4})");
            var revealed=vm.Step(0);
            SimulationCheck(Array.FindAll(start.units,u=>u.kind=="hero").Length==10 &&
                !Array.Exists(hidden.units,u=>u.id=="h6") && Array.Exists(revealed.units,u=>u.id=="h6"),"fog projection");
            var tape=new Snapshot[61];
            for(int j=0;j<tape.Length;j++)
            {
                if(j==0||j==6)Eval("const late="+(j==0?"false":"true")+";"+@"const m=battle,at=j=>m.players.find(h=>h.id===(j?'h'+j:'local'));
for(let j=0;j<10;j++){let slot=late?0:[2,0,0,0,0][j%5];if(late&&j%5!==0)continue;
const p=at(j),u=at((j+5)%10);if(p.hero==='crownslayer')slot=2;
const result=ashRemoteOrder({player:p.id,order:{type:'skill',i:slot,p:{x:u.x,z:u.z,target:u.id},target:u.id}});
if(result!=='ok')throw Error(p.hero+': '+result)}");
                tape[j]=vm.Step(j==0?0:1);
                if(j%5==0)yield return null;
            }
            activeMap=map;
            OpenBattlefield(map);
            battlefield.SetCameraLock(true);
            battlefield.SetCameraScale(.82f);
            battlefield.PrepareCamera(start,LocalId);
            long prepStart=Clock.GetTimestamp();
            battlefield.PrepareEffects();
            battlefield.PrepareOpeningCues(options.hero);
            double initMs=(Clock.GetTimestamp()-prepStart)*1000d/Clock.Frequency;
            yield return null;
            long artStart=Clock.GetTimestamp();
            foreach(var unit in start.units)if(unit.kind=="hero")battlefield.PrepareHeroArt(unit.hero);
            double artMs=(Clock.GetTimestamp()-artStart)*1000d/Clock.Frequency;
            Debug.Log($"BURST_LOAD21 four={four} initMs={initMs:F3} artMs={artMs:F3} prepWallMs={(Clock.GetTimestamp()-prepStart)*1000d/Clock.Frequency:F3}");
            var area=new Rect(0,0,Screen.width/InterfaceScale,Screen.height/InterfaceScale);
            var mini=MiniRect(area);
            var dock=BattleDock(area);
            var hud=gameObject.AddComponent<TeamfightSmoke>();
            void Sync(Snapshot v){localView=v;battlefield.Sync(v,"A",LocalId);}
            Sync(start);
            hud.paint=()=>{
                GUI.matrix=Matrix4x4.Scale(new Vector3(InterfaceScale,InterfaceScale,1));
                if(interfaceFont!=null)GUI.skin.font=interfaceFont;
                PrepareBattleStyles();
                battlefield.Overlay(area,options.team,LocalId,null,false,null,null,false,dock,mini);
                DrawBattleDock(dock,Array.Find(localView.units,u=>u.id==LocalId),BattleHero(options.hero));
            };
            Debug.Log($"BURST_DEVICE {SystemInfo.graphicsDeviceName} size={Screen.width}x{Screen.height} hz={Screen.currentResolution.refreshRateRatio.value} vsync={QualitySettings.vSyncCount}");
            for(int i=0;i<90;i++){battlefield.AnimateOperators(start.time+.001f*i);yield return null;}
            var syncTimes=new double[720];
            var rows=new (int pass,int frame,int focus,double ms,double draw,long bytes,int gc)[900];
            int n=0;
            double ms=1000d/Clock.Frequency;
            for(int pass=0;pass<4;pass++)
            {
                if(pass>0){battlefield.ResetPresentation();Sync(start);for(int j=0;j<15;j++)yield return null;}
                for(int f=0;f<180;f++)
                {
                    int gc=GC.CollectionCount(0);
                    long alloc=GC.GetAllocatedBytesForCurrentThread();
                    bool focused=Application.isFocused;
                    long t=Clock.GetTimestamp();
                    if(f%3==0){Sync(tape[f/3]);syncTimes[n]=(Clock.GetTimestamp()-t)*ms;}
                    battlefield.AnimateOperators(localView.time+(f%3)/60f);
                    double draw=(Clock.GetTimestamp()-t)*ms;
                    long bytes=GC.GetAllocatedBytesForCurrentThread()-alloc;
                    yield return null;
                    rows[n++]=(pass,f,focused?1:0,(Clock.GetTimestamp()-t)*ms,draw,bytes,GC.CollectionCount(0)-gc);
                    if(hud.error!=null)throw hud.error;
                }
            }
            battlefield.ResetPresentation();Sync(start);
            for(int i=0;i<10;i++)yield return null;
            for(int j=0;j<12;j++)
            {
                Sync(hidden);
                SimulationCheck(!battlefield.BurstVisible("h6"),"stale hidden duke");
                for(int l=0;l<5;l++)yield return null;
                int gc=GC.CollectionCount(0);
                long alloc=GC.GetAllocatedBytesForCurrentThread();
                bool focused=Application.isFocused;
                long t=Clock.GetTimestamp();
                Sync(revealed);
                double draw=(Clock.GetTimestamp()-t)*ms;
                long bytes=GC.GetAllocatedBytesForCurrentThread()-alloc;
                yield return null;
                rows[n++]=(4,j,focused?1:0,(Clock.GetTimestamp()-t)*ms,draw,bytes,GC.CollectionCount(0)-gc);
                SimulationCheck(battlefield.BurstVisible("h6"),"missing duke");
                for(int l=0;l<5;l++)yield return null;
            }
            using(var file=new StreamWriter(Path.Combine(folder,"burst.csv")))
            {
                file.WriteLine("pass,frame,focus,intervalMs,presentationMs,managedBytes,gc0");
                for(int j=0;j<n;j++)
                {
                    var x=rows[j];
                    file.WriteLine(FormattableString.Invariant($"{x.pass},{x.frame},{x.focus},{x.ms:F4},{x.draw:F4},{x.bytes},{x.gc}"));
                }
            }
            using(var stages=new StreamWriter(Path.Combine(folder,"stages21.csv")))
            {
                stages.WriteLine("pass,frame,syncMs,animateMs");
                for(int i=0;i<syncTimes.Length;i++)
                    stages.WriteLine(FormattableString.Invariant($"{rows[i].pass},{rows[i].frame},{syncTimes[i]:F4},{rows[i].draw-syncTimes[i]:F4}"));
            }
            // The capture pass never contributes to the timings above.
            battlefield.ResetPresentation();
            Sync(start);
            var end=new WaitForEndOfFrame();
            for(int j=-2;j<=25;j++)
            {
                if(j==-2)Sync(hidden);
                else if(j==-1)Sync(revealed);
                else Sync(tape[j]);
                battlefield.AnimateOperators(localView.time+.012f);
                yield return null;
                if(j<0||j==2||j==12||j==17||j==25)
                {
                    yield return end;
                    SaveFrontFrame(folder,"stage"+j);
                    Debug.Log($"BURST_SAMPLE tick={j} active={battlefield.EffectSamples254(out string materials)} {materials}");
                }
            }
            hud.paint=null;Destroy(hud);
            Debug.Log($"BURST_PASS samples={n} heroes=10 casts=12 fog=12");
        }
    }
    public sealed partial class Battlefield
    {
        internal bool BurstVisible(string id)=>actors.TryGetValue(id,out var a) && a.root.activeInHierarchy;
    }
}
#endif
