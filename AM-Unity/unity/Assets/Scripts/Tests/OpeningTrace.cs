#if UNITY_STANDALONE_WIN
using System;
using System.IO;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Opt-in only. Fixed buffers, no file IO or string formatting until
        // after the 2s opening sample. No change to game time or input.
        OpeningTrace openingTrace;
        sealed class OpeningTrace
        {
            struct Row
            {
                internal int frame,gc;
                internal string stage;
                internal double stamp;
            }
            const int Capacity=8192;
            readonly Row[] events=new Row[Capacity];
            readonly FrameTiming[] timing=new FrameTiming[2048], scratch=new FrameTiming[1];
            readonly Camera camera;
            readonly double start=Time.realtimeSinceStartupAsDouble;
            readonly int collections=GC.CollectionCount(0);
            int used,samples;
            internal OpeningTrace(Camera cam)
            {
                camera=cam;
                Camera.onPreCull+=Pre;
                Camera.onPostRender+=Post;
                Mark("launch");
            }
            void Pre(Camera cam){if(cam==camera)Mark("cameraBegin");}
            void Post(Camera cam){if(cam==camera)Mark("cameraEnd");}
            internal void Mark(string stage)
            {
                if(used>=events.Length)return;
                events[used++]=new Row{frame=Time.frameCount,stage=stage,
                    stamp=(Time.realtimeSinceStartupAsDouble-start)*1000,gc=GC.CollectionCount(0)-collections};
            }
            internal void Sample()
            {
                Mark("update");
                FrameTimingManager.CaptureFrameTimings();
                // Timestamped samples are returned with a delay. Never pair
                // them with the frame that happens to read the counters.
                if(samples<timing.Length && FrameTimingManager.GetLatestTimings(1,scratch)>0 &&
                    (samples==0 || scratch[0].frameStartTimestamp>timing[samples-1].frameStartTimestamp))
                    timing[samples++]=scratch[0];
            }
            internal void Save(string folder,string side)
            {
                Camera.onPreCull-=Pre;
                Camera.onPostRender-=Post;
                Mark("finish");
                using(var csv=new StreamWriter(Path.Combine(folder,"opening-"+side+".csv")))
                {
                    csv.WriteLine("frame,stage,ms,gc0");
                    for(int i=0;i<used;i++)
                    {
                        var e=events[i];
                        csv.WriteLine(FormattableString.Invariant($"{e.frame},{e.stage},{e.stamp:F4},{e.gc}"));
                    }
                }
                using(var csv=new StreamWriter(Path.Combine(folder,"render-"+side+".csv")))
                {
                    csv.WriteLine("start,cpuMs,mainMs,waitMs,renderMs,gpuMs,present,complete");
                    for(int i=0;i<samples;i++)
                    {
                        var f=timing[i];
                        csv.WriteLine(FormattableString.Invariant($"{f.frameStartTimestamp},{f.cpuFrameTime:F4},{f.cpuMainThreadFrameTime:F4},{f.cpuMainThreadPresentWaitTime:F4},{f.cpuRenderThreadFrameTime:F4},{f.gpuFrameTime:F4},{f.cpuTimePresentCalled},{f.cpuTimeFrameComplete}"));
                    }
                }
                Debug.Log($"OPENING_TRACE side={side} markers={used} timing={samples} frequency={FrameTimingManager.GetCpuTimerFrequency()} feature={FrameTimingManager.IsFeatureEnabled()}");
            }
        }
    }
}
#endif
