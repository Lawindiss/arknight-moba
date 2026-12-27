#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Profiling;
using Newtonsoft.Json.Linq;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static void Memory22(string key)
        {
            Check22(GetProcessMemoryInfo(GetCurrentProcess(),out var p,(uint)System.Runtime.InteropServices.Marshal.SizeOf<ProcessMemory>()) && p.resident!=UIntPtr.Zero,"memory sampling");
            Debug.Log($"R22_MEM {key} rss={p.resident.ToUInt64()} peak={p.peak.ToUInt64()} managed={GC.GetTotalMemory(false)} unity={Profiler.GetTotalAllocatedMemoryLong()}");
        }
        void Confirm22(List<CombatEvent> played=null)
        {
            Check22(playingReplay!=null && localView!=null,"seek "+replayMessage);
            var events=localView.events??Array.Empty<CombatEvent>();
            var ids=new HashSet<int>();
            foreach(var ev in events)Check22(ids.Add(ev.id),"duplicate event "+ev.id);
            var hits=(HashSet<int>)typeof(Battlefield).GetField("hitIds",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(battlefield);
            // Ongoing playback sends only deltas. Include still-active hits from prior deltas,
            // but a discontinuous seek must be explainable entirely by its new snapshot.
            var valid=new HashSet<int>((played??events.ToList()).Where(e=>
                (e.type=="hit" && localView.time-e.time<=.7f || e.type=="shieldBreak" && localView.time-e.time<.46f)
                && e.time<=localView.time).Select(e=>e.id));
            Check22(hits.All(valid.Contains),"residual hit");
            Check22(!pausedReplay || media.ReplayQuiet21C,"audio not stopped");
            Check22(localView.units.Concat(localView.roster).All(x=>string.IsNullOrEmpty(x.hex254?.token) &&
                (x.hex254?.cards==null || x.hex254.cards.Length==0)),"offer leak");
        }
        // Read the recorded fog array independently of the runtime decoder, including
        // frames in which an unchanged property is carried over from the previous tick.
        string Fog22(string input,int tick,string team)
        {
            var chunk=replayInfo.chunks[activeChunk];
            var data=JObject.Parse(File.ReadAllText(Path.Combine(input,"chunk-"+chunk.index+".json")));
            JToken fog=null;
            foreach(var f in data["frames"])
            {
                var set=f["full"]??f["set"];
                if(set["time"]!=null && (double)set["time"]>tick/20d+.001)break;
                if(set["visionTeams165"]!=null)fog=set["visionTeams165"][team];
            }
            Check22(fog!=null,"missing stored vision");
            return string.Join(",",fog.Select(o=>{
                var v=JsonUtility.FromJson<WorldEffect>(o.ToString(Newtonsoft.Json.Formatting.None));
                return $"{Mathf.RoundToInt(v.x*100)}:{Mathf.RoundToInt(v.z*100)}:{Mathf.RoundToInt(v.r*100)}";
            }).OrderBy(v=>v,StringComparer.Ordinal));
        }
        IEnumerator Local22(string role,string folder,string root)
        {
            if(role=="solo")
            {
                // Accelerated recorded sessions use the regular fixed step, recording writer and VM.
                // No simulator state, rewards, map or damage overrides.
                options.training=true;
                options.seats=null;options.record=true;
                localMatch.Begin(options);StartRecording();
                string dir=recording;
                Snapshot view=null;
                for(int j=1;j<=3660;j++)
                {
                    view=localMatch.Step(5);WriteReplayPart(5);
                    if(j%240==0)Debug.Log($"R22_OFFLINE time={view.time}");
                    if(!string.IsNullOrEmpty(view.winner))break;
                    if(j%12==0)yield return null;
                }
                FinishRecording();
                Check22(view.time>=900 && File.Exists(Path.Combine(dir,"meta.json")),"offline length");
                Debug.Log($"R22_OFFLINE_END time={view.time} units={view.units.Length}");
                yield break;
            }
            Check22(role=="review" || role=="exchange","mode");
            var recorded=Path.Combine(folder,"host","library");
            if(!Directory.Exists(recorded))recorded=Path.Combine(folder,"library");
            var original=Directory.GetDirectories(recorded).Single(d=>File.Exists(Path.Combine(d,"meta.json")));
            string input=original;
            Memory22("entry");
            if(role=="exchange")
            {
                string export=Path.Combine(root,"本机录像","试炼和联机回放");
                while(export.Length<183)export=Path.Combine(export,"文件名与中文路径兼容测试");
                Directory.CreateDirectory(export);
                export=Path.Combine(export,"同机长局·重连和回放.arkreplay");
                double start=Clock22;
                yield return StartCoroutine(ReplayTransfer(export,original));
                Check22(File.Exists(export),"export "+replayMessage);
                Debug.Log($"R22_SAVED length={export.Length} seconds={Clock22-start:F3} bytes={new FileInfo(export).Length}");
                Memory22("exported");
                start=Clock22;
                yield return StartCoroutine(ReplayTransfer(export));
                Check22(recentReplay!=null && records.Length==1,"import "+replayMessage);
                Debug.Log($"R22_IMPORTED seconds={Clock22-start:F3}");
                input=recentReplay;
            }
            double started=Clock22;
            LoadReplay(input);
            Check22(playingReplay==input,"open "+replayMessage);
            double load=(Clock22-started)*1000;
            ToggleReplayPause();Confirm22();
            float duration=replayInfo.duration;
            int chunks=replayInfo.chunks.Length;
            Debug.Log($"R22_OPEN ms={load:F2} duration={duration:F3} chunks={chunks} markers={replayInfo.markers.Length}");
            Memory22("loaded");
            yield return new WaitForEndOfFrame();SaveFrontFrame(root,"first");
            int seen=0;
            foreach(string p in new[]{"host","guest"})
            {
                string path=Path.Combine(folder,p,"clock.tsv");
                if(!File.Exists(path))continue;
                var rows=File.ReadLines(path).Skip(1).Select(x=>x.Split('\t')).Where(x=>x.Length>=9 && int.Parse(x[0])%2==0).ToArray();
                var selected=new List<string[]>();
                foreach(int tick in new[]{0,150,196,300,(int)(duration*10),(int)(duration*20-100)})
                    selected.Add(rows.OrderBy(x=>Math.Abs(int.Parse(x[0])-tick)).First());
                foreach(var row in selected)
                {
                    int tick=int.Parse(row[0]);
                    replayTeam=row[4];Seek(tick/20f+.002f);Confirm22();
                    string archivedFog=Fog22(input,tick,replayTeam);
                    if(archivedFog!=row[8])Debug.Log($"R22_RECORDING_FOG_DIFF role={p} tick={tick}");
                    bool same=Sight22(localView)==row[7]+"\t"+archivedFog;
                    if(!same)Debug.Log($"R22_DIFFERENT {p} {tick} {Sight22(localView)}");
                    Check22(same && Mathf.RoundToInt(localView.time*20)==tick,"live visibility or archived fog mismatch "+p+" "+tick);
                    seen++;
                }
                Debug.Log($"R22_FOG {p} team={replayTeam} samples={selected.Count}");
            }
            var times=new List<double>();
            var states=new Dictionary<string,string>();
            float[] points={0,duration-.001f,duration*.5f,2,duration*.8f,7.55f,duration*.3f,duration,11f,duration*.7f,duration*.1f,duration*.4f};
            for(int i=0;i<48;i++)
            {
                int n=i%points.Length;
                replayTeam=(i/12)%2==0?(n%2==0?"A":"E"):(n%2==0?"E":"A");
                float target=points[n];
                int before=activeChunk;
                started=Clock22;
                Seek(target);
                double ms=(Clock22-started)*1000;
                Check22(activeChunk!=before && pausedReplay && Mathf.Abs(localView.time-target)<.13f,"jump "+i);
                times.Add(ms);
                Confirm22();
                string key=n+replayTeam;
                var sig=Sight22(localView)+"|"+string.Join(",",(localView.events??Array.Empty<CombatEvent>()).Select(e=>e.id));
                if(states.TryGetValue(key,out var previous))Check22(previous==sig,"inconsistent revisit "+key);
                states[key]=sig;
                Debug.Log($"R22_SEEK i={i} team={replayTeam} tick={Mathf.RoundToInt(localView.time*20)} ms={ms:F3} units={localView.units.Length}");
                if(i==2 || i==14)
                {
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(root,"middle-"+replayTeam);
                }
                if(i%8==7)Memory22("seek"+(i+1));
                yield return null;
            }
            replayTeam="all";
            Seek(Mathf.Min(duration*.4f,31.55f));
            string follow=localView.units.First(x=>x.kind=="hero" && x.alive).id;
            Follow(follow);Check22(followId==follow,"follow");
            replaySpeed=3;
            float origin=replayTime;
            ToggleReplayPause();
            var emitted=new HashSet<int>();
            var played=(localView.events??Array.Empty<CombatEvent>()).ToList();
            double limit=Clock22+15;
            float last=localView.time;
            while(replayTime<origin+5.4f && Clock22<limit)
            {
                yield return null;
                if(localView.time<=last)continue;
                foreach(var ev in localView.events??Array.Empty<CombatEvent>())
                    Check22(emitted.Add(ev.id),"continuous double event "+ev.id);
                played.AddRange(localView.events??Array.Empty<CombatEvent>());
                Confirm22(played);
                last=localView.time;
            }
            Check22(replayTime>=origin+5.4f,"2x");
            ToggleReplayPause();Confirm22(played);
            Debug.Log($"R22_PLAY 2x delta={replayTime-origin:F2} unique={emitted.Count}");
            yield return new WaitForEndOfFrame();SaveFrontFrame(root,"follow");
            Follow("");
            foreach(string kind in new[]{"heroKill36","towerDestroyed","end"})
            {
                var mark=replayInfo.markers.FirstOrDefault(x=>x.type==kind);
                if(mark==null){Debug.Log("R22_ABSENT "+kind);continue;}
                Seek(mark.time-.25f);Confirm22();
                SeekMarker(mark);Confirm22();
                var hit=localView.events.Any(x=>x.type==kind && Mathf.Abs(x.time-mark.time)<.004f);
                Debug.Log($"R22_EVENT {kind} time={mark.time} present={hit}");
                Check22(hit,"marker "+kind);
                yield return new WaitForEndOfFrame();SaveFrontFrame(root,"event-"+kind);
                Seek(mark.time+.35f);Confirm22();
            }
            Seek(duration);Confirm22();
            var winner=localView.winner;
            Debug.Log($"R22_OUTCOME winner={winner} tick={Mathf.RoundToInt(localView.time*20)} duration={duration}");
            yield return new WaitForEndOfFrame();SaveFrontFrame(root,"last");
            ReplayReturn();Check22(library,"return");
            LoadReplay(input);Check22(playingReplay==input && replayTime==0,"reopen");
            ReplayReturn();
            yield return null;
            Memory22("closed");
            yield return Resources.UnloadUnusedAssets();
            GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
            yield return null;Memory22("afterGC");
            times.Sort();
            Debug.Log($"R22_SUMMARY jumps={times.Count} median={times[23]:F2} p95={times[45]:F2} max={times.Last():F2} seen={seen}");
        }
    }
}
#endif
