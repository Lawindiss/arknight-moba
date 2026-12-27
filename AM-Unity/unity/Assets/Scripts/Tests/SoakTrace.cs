#if UNITY_STANDALONE_WIN
using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        StallTrace stallTrace;

        // Diagnostic runs only. Trace the previous LateUpdate and UI repaint,
        // then the current Update, all on the same coroutine-to-coroutine clock.
        sealed class StallTrace
        {
            public static double Clock=>Time.realtimeSinceStartupAsDouble*1000;
            public double syncStart,syncEnd,mediaEnd,lateStart,lateEnd,guiStart;
            double guiTotal,lastGui,updateStart;
            int collections=GC.CollectionCount(0);
            readonly string[] rows=new string[256];
            int count;
            readonly MethodInfo eval=typeof(EmbeddedMatch).GetMethod("Call",BindingFlags.Instance|BindingFlags.NonPublic);

            public StallTrace(EmbeddedMatch match)
            {
                // Install a one-shot stopwatch around the existing first live
                // step. No speculative ticks or calls to the match RNG.
                eval.Invoke(match,new object[]{null,@"(()=>{
                  const normal=ashDeltaStep;
                  ashDeltaStep=function(n){
                    if(!n)return normal(n);
                    ashDeltaStep=normal;
                    const start=Date.now(), tick=ashLocalTick,pack=ashDeltaSnapshot;
                    let simulated,projected;
                    ashLocalTick=function(){tick();simulated=Date.now()};
                    ashDeltaSnapshot=function(...args){projected=Date.now();return pack(...args)};
                    try {
                      const view=normal(n);
                      globalThis.traceFirst=[simulated-start,projected-simulated,Date.now()-projected].join(',');
                      return view;
                    } finally {ashLocalTick=tick;ashDeltaSnapshot=pack}
                  };
                })();"});
            }
            public void BeginUpdate()=>updateStart=Clock;
            public void EndGui(){lastGui=Clock;guiTotal+=lastGui-guiStart;}
            public void Sample(double elapsed,double ms,Snapshot view)
            {
                double end=Clock;
                int gc=GC.CollectionCount(0);
                if((ms>11 || (view.time>19.45f && view.time<20.05f && syncEnd>0)) && count<rows.Length)
                {
                    var events=view.events;
                    var ev=events!=null && events.Length>0 ? events[events.Length-1] : null;
                    rows[count++]=FormattableString.Invariant($"{elapsed:F4},{view.time:F2},{ms:F3},{gc-collections},{lateEnd-lateStart:F3},{guiTotal:F3},{(lastGui==0?0:updateStart-lastGui):F3},{end-updateStart:F3},{syncEnd-syncStart:F3},{mediaEnd-syncEnd:F3},{view.units.Length},{events?.Length??0},{ev?.type},{ev?.from},{ev?.hero},{ev?.time}");
                }
                collections=gc;
                guiTotal=lastGui=syncStart=syncEnd=mediaEnd=lateStart=lateEnd=0;
            }
            public void Save(string folder,int game,EmbeddedMatch match)
            {
                var durations=eval.Invoke(match,new object[]{null,"String(globalThis.traceFirst)"});
                Debug.Log("SOAK_VM_FIRST tick,snapshot,pack (ms) "+durations);
                using var file=new StreamWriter(Path.Combine(folder,"stalls-"+game+".csv"));
                file.WriteLine("wall,game,frameMs,gc,lateMs,guiMs,afterGuiMs,updateMs,syncMs,mediaMs,units,events,type,source,hero,eventTime");
                for(int i=0;i<count;i++)file.WriteLine(rows[i]);
            }
        }
    }
}
#endif
