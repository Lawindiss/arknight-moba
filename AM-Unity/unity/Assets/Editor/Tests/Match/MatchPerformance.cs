using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using AshLan;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using Debug=UnityEngine.Debug;

// Sample the same native V8, JSON and Unity presentation path as a local match.
// This is CPU wall time per rule update, independent of frame pacing and GPU.
public static class MatchPerformance
{
    static long Stamp() => Stopwatch.GetTimestamp();
    static double Ms(long ticks) => ticks*1000.0/Stopwatch.Frequency;
    static void Report(string label,long[] ticks)
    {
        Array.Sort(ticks);
        Debug.Log($"MATCH_PERF {label} n={ticks.Length} median_ms={Ms(ticks[ticks.Length/2]):F3} p95_ms={Ms(ticks[ticks.Length*95/100]):F3} mean_ms={Ms(ticks.Sum())/ticks.Length:F3}");
    }

    public static void Run() => Measure(true);
    public static void RunStandard() => Measure(false);

    static void Measure(bool training)
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("MatchPerformance.Run requires batch mode");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        using var match=new EmbeddedMatch();
        // Seed only this isolated VM, without introducing deterministic live matches.
        typeof(EmbeddedMatch).GetMethod("Call",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(match,
            new object[]{null,"Math.random=(()=>{let seed=42205;return ()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);})();"});
        var map=match.Begin(new MatchOptions {map="sanctuary-forest-185",hero="chen",training=training});
        match.Step(2);
        var camera=new GameObject("Benchmark camera").AddComponent<Camera>();
        camera.aspect=16f/9;
        var field=new Battlefield(camera,map,Texture2D.whiteTexture);
        // In a regular match let 5v5 waves develop before the measured interval.
        // The final 210 warmup updates exercise all presentation paths as usual.
        if(!training)for(int n=0;n<198;n++)match.Step(5);
        var view=training ? NeutralSmoke.Activate(match) : match.Step(2);
        var seen=view.units.Count(u=>u.neutral163 && u.alive);
        if(training && seen!=16)throw new InvalidDataException("Need a fully populated jungle");
        if(!string.IsNullOrEmpty(view.winner))throw new InvalidDataException("Benchmark match already ended");
        long start=Stamp();
        field.Sync(view,"A","local");
        long elapsed=Stamp()-start;
        Debug.Log($"MATCH_PERF initial_sync_ms={Ms(elapsed):F3} live_neutrals={seen}");

        const int warmup=210,count=420;
        var step=new long[count];var sync=new long[count];var total=new long[count];var draws=new long[count];
        string dir=ReliefAuthoring.Argument("-reliefEvidence",null);
        using var csv=dir==null?null:new StreamWriter(Path.Combine(Directory.CreateDirectory(dir).FullName,"cpu.csv"));
        csv?.WriteLine("step,units,events,step_us,presentation_us,inbetween_us");
        int units=0,events=0;
        for(int i=-warmup;i<count;i++)
        {
            long t0=Stamp();
            view=match.Step(1);
            long t1=Stamp();
            field.Sync(view,"A","local");
            field.AnimateOperators(view.time);
            long t2=Stamp();
            field.AnimateOperators(view.time+1f/60);
            field.AnimateOperators(view.time+2f/60);
            long t3=Stamp();
            if(i<0)continue;
            step[i]=t1-t0;sync[i]=t2-t1;total[i]=t2-t0;draws[i]=t3-t2;
            units+=view.units.Length;events+=view.events.Length;
            csv?.WriteLine($"{i},{view.units.Length},{view.events.Length},{(int)(Ms(t1-t0)*1000)},{(int)(Ms(t2-t1)*1000)},{(int)(Ms(t3-t2)*1000)}");
        }
        if(!string.IsNullOrEmpty(view.winner))throw new InvalidDataException("Match ended during measurement");
        Report("rules_and_decode",step);
        Report("sync_and_late",sync);
        Report("tick_total",total);
        Report("two_intermediate_poses",draws);
        // The editor's Mono can return zero for per-thread allocations. Measure
        // used heap deltas separately, skipping ticks that cross a collection.
        // This estimates managed heap growth, not total or per-thread allocations.
        long growth=0;
        int samples=0;
        for(int i=0;i<60;i++)
        {
            int collections=GC.CollectionCount(0);
            long used=Profiler.GetMonoUsedSizeLong();
            view=match.Step(1);
            field.Sync(view,"A","local");
            field.AnimateOperators(view.time);
            long delta=Profiler.GetMonoUsedSizeLong()-used;
            if(GC.CollectionCount(0)!=collections || delta<0)continue;
            growth+=delta;
            samples++;
        }
        Debug.Log($"MATCH_PERF heap_samples={samples} mean_growth_bytes={(samples==0?"unavailable":(growth/samples).ToString())}");
        Debug.Log($"MATCH_PERF_PASS training={training} unit_samples={units} event_samples={events} match_time={view.time:F2}");
    }
}
