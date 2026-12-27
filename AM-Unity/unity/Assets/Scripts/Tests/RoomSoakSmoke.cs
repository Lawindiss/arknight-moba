#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace AshLan
{
    public sealed partial class LanClient
    {
        bool soakActive,soakDrain;

        // Unity's Mono Process.WorkingSet64 returns zero on some Win64 players.
        [StructLayout(LayoutKind.Sequential)]
        struct ProcessMemory
        {
            public uint size,faults;
            public UIntPtr peak,resident,peakPaged,paged,peakNonPaged,nonPaged,pageFile,peakPageFile;
        }
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("psapi.dll",SetLastError=true)]
        static extern bool GetProcessMemoryInfo(IntPtr process,out ProcessMemory memory,uint size);
        static long ResidentBytes()
        {
            if(!GetProcessMemoryInfo(GetCurrentProcess(),out var data,(uint)Marshal.SizeOf<ProcessMemory>()) ||
                data.resident==UIntPtr.Zero)throw new InvalidOperationException("Cannot sample player working set");
            return checked((long)data.resident.ToUInt64());
        }

        // Global percentiles must cover individual frames, not the percentiles of
        // the 10 s windows. Keep 0.01 ms bins and a last bin for stalls >= 1 s.
        sealed class SoakHistogram
        {
            readonly int[] bins=new int[100001];
            public int Count { get; private set; }
            public int OverBudget { get; private set; }
            public double Peak { get; private set; }
            public void Add(double ms,double budget)
            {
                Count++;
                if(ms>budget)OverBudget++;
                Peak=Math.Max(Peak,ms);
                bins[(int)Math.Min(Math.Ceiling(ms*100),bins.Length-1)]++;
            }
            public string Row(string name)
            {
                double P(double q)
                {
                    int rank=(int)Math.Ceiling(q*Count);
                    for(int i=0;i<bins.Length;i++)if((rank-=bins[i])<=0)return i*.01;
                    return 0;
                }
                return string.Format(CultureInfo.InvariantCulture,"{0},{1},{2:F2},{3:F2},{4:F2},{5:F3},{6}",
                    name,Count,P(.5),P(.95),P(.99),Peak,OverBudget);
            }
        }

        sealed class SoakMetrics
        {
            readonly SoakHistogram allFrames=new SoakHistogram(),allTicks=new SoakHistogram(),
                allPublish=new SoakHistogram(),allArchive=new SoakHistogram(),allWorker=new SoakHistogram(),
                allBatches=new SoakHistogram();
            readonly List<double> frames=new List<double>();
            readonly List<double> ticks=new List<double>();
            readonly List<double> broadcasts=new List<double>();
            readonly List<double> archives=new List<double>();
            readonly List<double> workers=new List<double>();
            readonly List<double> batches=new List<double>();
            int catchupSteps,workerOverBudget;
            // Keep one timing sample per rendered frame during short captures.
            // The in-process guest workload below is not a real host's render cost.
            readonly List<(double t,double frame,double pump,double map,double parse,int snapshots)> phases =
                new List<(double,double,double,double,double,int)>(16384);
            double firstLogic,firstSend;
            public double Deploy,StartMap,Decode;
            public void Phase(double t,double frame,double pump,double map,double parse,int snapshots)
            {
                if(phases.Count<32768)phases.Add((t,frame,pump,map,parse,snapshots));
            }

            public void Measure(int count,double logicMs,double publishMs,double archiveMs)
            {
                lock(ticks)
                {
                    double totalMs=logicMs+publishMs+archiveMs;
                    if(allWorker.Count==0){firstLogic=logicMs;firstSend=publishMs;}
                    if(count==1)
                    {
                        ticks.Add(logicMs);
                        broadcasts.Add(publishMs);
                        archives.Add(archiveMs);
                        workers.Add(totalMs);
                        if(totalMs>50)workerOverBudget++;
                        allTicks.Add(logicMs,50);
                        allPublish.Add(publishMs,50);
                        allArchive.Add(archiveMs,50);
                        allWorker.Add(totalMs,50);
                    }
                    else { batches.Add(logicMs);catchupSteps+=count;allBatches.Add(totalMs,50*count); }
                }
            }
            public void Frame(double elapsedMs)
            {
                frames.Add(elapsedMs);
                allFrames.Add(elapsedMs,1000.0/60);
            }
            public void Save(string folder)
            {
                var rows=new List<string>{
                    "sample,count,p50,p95,p99,max,overBudget",allFrames.Row("frame"),
                    allTicks.Row("tick"),allPublish.Row("publish"),allArchive.Row("record"),
                    allWorker.Row("worker")};
                if(allBatches.Count>0)rows.Add(allBatches.Row("catchupWorker"));
                File.WriteAllLines(Path.Combine(folder,"soak-distribution.csv"),rows);
                using var trace=new StreamWriter(Path.Combine(folder,"soak-phases.csv"));
                trace.WriteLine("elapsedSec,frameMs,previousGuestPumpMs,previousGuestMapMs,previousGuestParseMs,previousSnapshots");
                foreach(var row in phases)
                    trace.WriteLine(FormattableString.Invariant($"{row.t:F4},{row.frame:F3},{row.pump:F3},{row.map:F3},{row.parse:F3},{row.snapshots}"));
                Debug.Log(FormattableString.Invariant($"SOAK_OPEN deployMs={Deploy:F2} firstLogicMs={firstLogic:F2} firstPublishMs={firstSend:F2}"));
            }
            static double Quantile(List<double> sorted,double q)=>
                sorted.Count==0?0:sorted[(int)Math.Ceiling(q*sorted.Count)-1];
            public string Flush()
            {
                lock(ticks)
                {
                    frames.Sort();ticks.Sort();broadcasts.Sort();batches.Sort();
                    archives.Sort();workers.Sort();
                    string result=string.Format(CultureInfo.InvariantCulture,
                        "{0},{1:F3},{2:F3},{3:F3},{4},{5:F3},{6:F3},{7:F3},{8},{9},{10:F3},{11:F3},{12:F3},"+
                        "{13:F3},{14:F3},{15:F3},{16:F3},{17:F3},{18}",
                        frames.Count,Quantile(frames,.5),Quantile(frames,.95),Quantile(frames,1),
                        ticks.Count,Quantile(ticks,.5),Quantile(ticks,.95),Quantile(ticks,.99),
                        batches.Count,catchupSteps,Quantile(batches,.95),Quantile(broadcasts,.95),Quantile(broadcasts,1),
                        Quantile(frames,.99),Quantile(archives,.95),Quantile(workers,.95),Quantile(workers,.99),
                        Quantile(workers,1),workerOverBudget);
                    frames.Clear();ticks.Clear();batches.Clear();broadcasts.Clear();catchupSteps=0;
                    archives.Clear();workers.Clear();workerOverBudget=0;
                    return result;
                }
            }
        }

        [Serializable] sealed class SoakClock
        {
            public float time=0;
            public string winner="";
        }

        static bool SoakSameView(Snapshot local,Snapshot peer)
        {
            if(local.units.Length!=peer.units.Length || local.events.Length!=peer.events.Length ||
                (local.winner??"")!=(peer.winner??""))return false;
            for(int i=0;i<local.units.Length;i++)
            {
                var a=local.units[i];var b=peer.units[i];
                if(a.id!=b.id || a.team!=b.team || a.alive!=b.alive || a.hp!=b.hp ||
                    a.x!=b.x || a.z!=b.z || a.level!=b.level)return false;
            }
            for(int i=0;i<local.events.Length;i++)
            {
                var a=local.events[i];var b=peer.events[i];
                if(a.id!=b.id || a.type!=b.type || a.from!=b.from || a.to!=b.to || a.n!=b.n || a.time!=b.time)
                    return false;
            }
            return SameEffects(local.vision,peer.vision) && SameEffects(local.fields23,peer.fields23) &&
                SameEffects(local.wards160,peer.wards160) && SameEffects(local.flyingProjectiles195,peer.flyingProjectiles195);
        }

        static bool SameEffects(WorldEffect[] left, WorldEffect[] right)
        {
            if (left == null || right == null) return left == right;
            if (left.Length != right.Length) return false;
            for (int i=0;i<left.Length;i++)
            {
                var a=left[i];var b=right[i];
                if(a==null || b==null) { if(a!=b)return false; continue; }
                if(a.id!=b.id || a.owner!=b.owner || a.team!=b.team || a.x!=b.x || a.z!=b.z ||
                    a.r!=b.r || a.radius!=b.radius || a.detectR!=b.detectR || a.start!=b.start || a.end!=b.end)
                    return false;
            }
            return true;
        }

        // Real 20 Hz player, VM owner, renderer and TCP fan-out. Hand control of
        // the ten seats to the normal disconnect AI, without closing the readers.
        // Sample one full client per team. The other seven still inflate every
        // received frame but only deserialize its clock and winner.
        IEnumerator ExerciseSoak(string folder,int seconds)
        {
            const string map="sanctuary-forest-185";
            bool hexSoak=Array.IndexOf(Environment.GetCommandLineArgs(),"-hexSoak")>=0;
            int privateFrames=0,publicFrames=0;
            bool scrim=Array.IndexOf(Environment.GetCommandLineArgs(),"-scrim")>=0;
            var heroes=scrim?Scrim.Heroes:new[]{"ulpian","chen","eyja","exusiai","saria","nearl2","texas2","logos","typhon","haruka"};
            double Now()=>Time.realtimeSinceStartupAsDouble;
            double deadline=Now()+60;
            while(!frontReady && loadFailure==null && Now()<deadline)yield return null;
            SimulationCheck(frontReady,"Roster "+loadFailure);
            soakActive=true;
            var metrics=new SoakMetrics();
            double completed=0,simulated=0;
            bool requireWinner=Array.IndexOf(Environment.GetCommandLineArgs(),"-soakUntilWin")>=0;
            bool record=Array.IndexOf(Environment.GetCommandLineArgs(),"-soakRecord")>=0;
            bool sawWinner=false;
            int game=0,checks=0;
            var roots=new List<GameObject>(128);
            long previousTx=0,previousRx=0;
            Directory.CreateDirectory(folder);
            using var csv=new StreamWriter(Path.Combine(folder,"soak.csv"),false){AutoFlush=true};
            csv.WriteLine("game,activeSeconds,simSeconds,matchSeconds,peers,lagSeconds,receivedSnapshots,sameViewChecks,txBytes,rxBytes,"+
                "workingSetBytes,unityAllocatedBytes,managedBytes,gc0,frames,frameP50,frameP95,frameMax,singleTicks,tickP50,tickP95,tickP99,"+
                "catchupBatches,catchupSteps,catchupP95,publishP95,publishMax,frameP99,recordP95,workerP95,workerP99,workerMax,"+
                "workerOverBudget,sceneTransforms,visibleUnits,winner");
            Debug.Log($"SOAK_MACHINE version={Application.unityVersion} system={SystemInfo.operatingSystem} cpu={SystemInfo.processorType} ramMiB={SystemInfo.systemMemorySize} gpu={SystemInfo.graphicsDeviceName} screen={Screen.width}x{Screen.height} map={map} target={seconds}");
            while(completed<seconds || simulated<seconds)
            {
                game++;
                soakDrain=false;
                SimulationCheck(EnsureLocalEngine(),"Initialize VM");
                typeof(EmbeddedMatch).GetMethod("Call",BindingFlags.Instance|BindingFlags.NonPublic)
                    .Invoke(localMatch,new object[]{null,"Math.random=(()=>{let seed=42205;return ()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);})();"});
                options.map=map;options.team="A";options.hero=heroes[0];
                options.training=options.trial=options.draft=false;
                if(scrim)Scrim.Pick(options,0);
                options.record=record;
                options.hexMode=hexSoak;
                soakRecordingRoot=record?Path.Combine(folder,"recordings"):null;
                var replay=record?new SoakRecording():null;
                var clients=new NativeRoom[9];
                bool checkEmotes=Array.IndexOf(Environment.GetCommandLineArgs(),"-emoteNetSmoke")>=0;
                bool signalSent=false,signalHost=false,signalPeer=false,signalCleared=false;
                bool teammateReceived=false,hiddenFromEnemy=false;
                var clocks=new float[9];
                var winners=new string[9];
                var sequences=new int[9];
                var receivedMap=new bool[clients.Length];
                var teamViews=new Snapshot[2];
                int received=0;
                try
                {
                    OpenRoom(true,loopbackOnly:true,loopbackPort:0);
                    SimulationCheck(nativeRoom?.Host==true && nativeRoom.HexMode==hexSoak,"Host setup");
                    deadline=Now()+25;
                    for(int i=0;i<clients.Length;i++)
                    {
                        int slot=i;
                        var choice=new MatchOptions{map=map,hero=heroes[i+1],team=i<4?"A":"E"};
                        if(scrim)Scrim.Pick(choice,i+1);
                        var client=clients[i]=new NativeRoom(choice,localMatch.Catalog,false,"127.0.0.1",
                            loopbackOnly:true,loopbackPort:nativeRoom.RoomPort);
                        client.Received=m=>
                        {
                            if(m.type=="error")throw new IOException(m.error);
                            if(m.type=="start" && map=="sanctuary-forest-185")
                            {
                                var mapStart=Now();
                                var board=m.decodedBoard??JsonUtility.FromJson<Config>(m.view).map;
                                metrics.StartMap+=(Now()-mapStart)*1000;
                                SimulationCheck(board.Tideworks && board.halfX==165.6f && board.walls23.Length==45+22
                                    && board.walls23[44].kind=="headrace"
                                    && board.brushes.Length==26 && board.brushes[25].id=="bank-reeds-1",
                                    "Guest map geometry "+slot);
                                for(int index=0;index<22;index++)
                                {
                                    var hull=board.walls23[45+index];
                                    string expected="hull254-tower"+(index<11?"A":"E")+(index%11);
                                    SimulationCheck(hull.kind=="towerFootprint" && hull.id==expected &&
                                        hull.points!=null && hull.points.Length>=3,"Guest tower collision "+slot+" "+expected);
                                }
                                receivedMap[slot]=true;
                            }
                            if(m.type!="snapshot")return;
                            if(!m.packedSnapshots || m.snapshotSequence<=sequences[slot])
                                throw new InvalidDataException("Unnumbered or stale guest frame");
                            sequences[slot]=m.snapshotSequence;
                            received++;
                            if(hexSoak || slot==0 || slot==4 || checkEmotes && slot==1)
                            {
                                var decodeStart=Now();
                                var view=m.decoded??JsonUtility.FromJson<Snapshot>(m.view);
                                metrics.Decode+=(Now()-decodeStart)*1000;
                                if(hexSoak)
                                {
                                    SimulationCheck(view.hexMode,"Missing guest mode");
                                    bool offer=false;
                                    foreach(var row in view.units)
                                    {
                                        var hex=row.hex254;
                                        if(hex==null || string.IsNullOrEmpty(hex.token) && !(hex.cards?.Length>0))continue;
                                        SimulationCheck(row.id==client.PlayerId && !offer && hex.cards?.Length==3,"Unexpected private offer");
                                        offer=true;
                                    }
                                    if(offer)privateFrames++;else publicFrames++;
                                }
                                if(checkEmotes && (slot==1 || slot==4) && view.time>1.1f && view.time<2.6f)
                                {
                                    var signal=Array.Find(view.units,h=>h.id==clients[0].PlayerId);
                                    if(slot==1)teammateReceived|=signal!=null && signal.emote001.seq>0 && signal.emote001.id==5;
                                    else
                                    {
                                        SimulationCheck(signal==null || (signal.emote001.seq==0 && signal.emote001ReadyAt==0),"Enemy signal through fog");
                                        hiddenFromEnemy=true;
                                    }
                                }
                                if(slot==0 || slot==4)
                                {
                                    teamViews[slot==0?0:1]=view;
                                    replay?.Observe(slot==0?"A":"E",view);
                                }
                                if(view.roster.Length!=10 || Array.TrueForAll(view.units,u=>u.id!=client.PlayerId))
                                    throw new InvalidDataException("Incomplete projection for guest "+slot);
                                clocks[slot]=view.time;winners[slot]=view.winner;
                            }
                            else
                            {
                                var clock=JsonUtility.FromJson<SoakClock>(m.view);
                                clocks[slot]=clock.time;winners[slot]=clock.winner;
                            }
                        };
                        // Make seat assignment deterministic. Otherwise the OS can
                        // reorder the nine connects and change the seeded lineup.
                        while(client.PlayerId==null)
                        {
                            SimulationCheck(Now()<deadline,"Seat assignment "+slot);
                            for(int j=0;j<=slot;j++)clients[j].Pump();
                            yield return null;
                        }
                        SimulationCheck(client.PlayerId=="guest"+(slot+1),"Unexpected seat order");
                    }
                    deadline=Now()+25;
                    bool ready=false;
                    while(!ready || nativeRoom.Seats.Length!=10 || !nativeRoom.CanStart)
                    {
                        SimulationCheck(Now()<deadline,"Joining guests");
                        foreach(var c in clients)c.Pump();
                        if(!ready && Array.TrueForAll(clients,c=>c.PlayerId!=null))
                        {
                            foreach(var c in clients)c.Ready();
                            ready=true;
                        }
                        yield return null;
                    }
                    double deployStarted=Now();
                    Deploy();
                    while(deployment!=null && Now()<deadline)yield return null;
                    SimulationCheck(deployment==null,"Room deployment timeout");
                    metrics.Deploy=(Now()-deployStarted)*1000;
                    SimulationCheck(scheduledBattle && localView?.time==0 && activeMap.id==map &&
                        localView.roster.Length==10 && nativeRoom.Playing,"Deploy host");
                    if(scrim)
                    {
                        foreach(var seat in options.seats)
                            SimulationCheck(Array.Exists(localView.roster,r=>r.id==seat.id && r.team==seat.team &&
                                r.hero==seat.hero && Scrim.HasSeat(r.team,r.hero)),"Wrong scrim seat "+seat.id);
                        Debug.Log("SCRIM_SEATS_PASS "+string.Join(",",heroes));
                    }
                    if(record)SimulationCheck(recording!=null && Path.GetDirectoryName(recording)==soakRecordingRoot,
                        "Missing isolated recording");
                    // Standard soak uses bots. Keep the sending guest under human
                    // control for the optional signalling test; bots cannot emote.
                    foreach(var seat in options.seats)
                        if(!checkEmotes || seat.id!=clients[0].PlayerId)localMatch.Disconnect(seat.id);
                    localMatch.MeasureStep=metrics.Measure;
                    localMatch.MeasureOpening=(vm,decode)=>
                        Debug.Log(FormattableString.Invariant($"SOAK_FIRST vmMs={vm:F2} decodeMs={decode:F2}"));
                    if(Array.IndexOf(Environment.GetCommandLineArgs(),"-traceSoak")>=0)
                        stallTrace=new StallTrace(localMatch);
                    double start=Now(),reportAt=start+10,lastChange=start,previousFrame=start;
                    float tick=-1,compared=-1,worstLag=0;
                    int startChecks=checks;
                    double lastPump=0;int lastCount=0;
                    metrics.StartMap=metrics.Decode=0;
                    while(true)
                    {
                        yield return null;
                        double now=Now(),elapsed=now-start;
                        SimulationCheck(localView!=null && nativeRoom?.Playing==true,"Lost host");
                        // now is sampled before Pump, so the previous pump belongs
                        // to this interval. Do not subtract it from actual frame times.
                        metrics.Phase(elapsed,(now-previousFrame)*1000,lastPump,metrics.StartMap,metrics.Decode,lastCount);
                        stallTrace?.Sample(elapsed,(now-previousFrame)*1000,localView);
                        metrics.StartMap=metrics.Decode=0;
                        int before=received;
                        double pumpStarted=Now();
                        foreach(var c in clients)c.Pump();
                        lastPump=(Now()-pumpStarted)*1000;
                        lastCount=received-before;
                        // Exclude the preceding menu and load from the first frame.
                        metrics.Frame((now-previousFrame)*1000.0);
                        previousFrame=now;
                        if(localView.time>tick){tick=localView.time;lastChange=now;}
                        SimulationCheck(now-lastChange<15,"Stalled simulation or final frame");
                        float slowest=localView.time;
                        for(int n=0;n<clients.Length;n++)slowest=Mathf.Min(slowest,clocks[n]);
                        worstLag=Mathf.Max(worstLag,localView.time-slowest);
                        SimulationCheck(worstLag<5,"Stale guest");
                        if(teamViews[0]?.time==tick && compared!=tick)
                        {
                            SimulationCheck(SoakSameView(localView,teamViews[0]),"Team A visibility, HP, winner or events");
                            compared=tick;checks++;
                        }
                        if(checkEmotes && tick>.6f)
                        {
                            if(!signalSent)
                            {
                                clients[0].Order(new BattleOrder{type="emote001",id="5"});
                                clients[0].Order(new BattleOrder{type="emote001",id="3"});
                                signalSent=true;
                            }
                            var sender=clients[0].PlayerId;
                            var hostRow=Array.Find(localView.units,h=>h.id==sender);
                            var peerRow=teamViews[0]==null?null:Array.Find(teamViews[0].units,h=>h.id==sender);
                            bool Displayed(Unit h)=>h!=null && h.emote001.seq>0 && h.emote001.id==5 && h.emote001ReadyAt>0;
                            signalHost|=Displayed(hostRow);
                            signalPeer|=Displayed(peerRow);
                            if(peerRow!=null && hostRow!=null)
                            {
                                SimulationCheck(hostRow.emote001.id!=3 && peerRow.emote001.id!=3,"Duplicate guest signal");
                                if(tick>=4 && signalHost && signalPeer && peerRow.emote001.seq==0 && hostRow.emote001.seq==0)
                                    signalCleared=true;
                            }
                        }
                        if(tick>2 && (teamViews[0]==null || teamViews[1]==null))
                            throw new InvalidDataException("Missing team view");
                        bool won=!string.IsNullOrEmpty(localView.winner);
                        // Update may already have submitted the next tick when
                        // the target was reached. Let the VM and all readers
                        // drain before closing counters or disposing the host.
                        soakDrain=(!requireWinner || sawWinner) && completed+elapsed>=seconds &&
                            simulated+tick>=seconds;
                        bool finish=won
                            ? Array.TrueForAll(winners,w=>w==localView.winner)
                            : soakDrain && pendingStep==null && slowest==tick;
                        // If a sample falls exactly on the final tick, wait
                        // for the guest acknowledgements before recording it.
                        if(finish || (!won && !soakDrain && now>=reportAt))
                        {
                            long workingSet=ResidentBytes();
                            SceneManager.GetActiveScene().GetRootGameObjects(roots);
                            int transforms=0;
                            foreach(var root in roots)transforms+=root.transform.hierarchyCount;
                            roots.Clear();
                            string line=string.Format(CultureInfo.InvariantCulture,
                                "{0},{1:F3},{2:F3},{3:F3},{4},{5:F3},{6},{7},{8},{9},{10},{11},{12},{13},{14},{15},{16},{17}",
                                game,completed+elapsed,simulated+tick,tick,clients.Length,worstLag,received,checks,
                                previousTx+nativeRoom.SentBytes,previousRx+nativeRoom.ReceivedBytes,
                                workingSet,Profiler.GetTotalAllocatedMemoryLong(),GC.GetTotalMemory(false),
                                GC.CollectionCount(0),metrics.Flush(),transforms,localView.units.Length,localView.winner);
                            csv.WriteLine(line);
                            Debug.Log("SOAK_SAMPLE "+line);
                            reportAt=now+10;worstLag=0;
                        }
                        if(!finish)continue;
                        if(map=="sanctuary-forest-185")
                            SimulationCheck(Array.TrueForAll(receivedMap,x=>x),"Missing guest map");
                        if(checkEmotes)
                        {
                            SimulationCheck(signalHost && signalPeer && signalCleared,$"Guest emote host={signalHost} peer={signalPeer} expired={signalCleared}");
                            SimulationCheck(teammateReceived && hiddenFromEnemy,$"Guest delivery team={teammateReceived} fog={hiddenFromEnemy}");
                            Debug.Log("EMOTE_NET_PASS guest=5 duplicate=rejected host=ok packed=ok expired=ok teammate=ok fog=ok");
                        }
                        SimulationCheck(checks>startChecks && Array.TrueForAll(sequences,s=>s>0),"No verified guest frames");
                        if(replay!=null)
                        {
                            replay.Folder=recording;
                            replay.Winner=localView.winner;
                            replay.Ticks=Mathf.RoundToInt(tick*20);
                        }
                        if(won)
                        {
                            SimulationCheck(Array.TrueForAll(clocks,clock=>clock==tick) && compared==tick,
                                "Final guest clocks and team view must match the host");
                            Debug.Log($"SOAK_WIN_PASS game={game} team={localView.winner} guests={winners.Length} ticks={Mathf.RoundToInt(tick*20)}");
                            if(!Application.isBatchMode && !sawWinner)
                            {
                                // The normal score panel loads inventory icons asynchronously.
                                var scores=localView.roster;
                                SimulationCheck(scores?.Length==10 && Array.TrueForAll(scores,r=>r.level>0),
                                    "Missing player rows on the final scoreboard");
                                float iconsUntil=Time.realtimeSinceStartup+10;
                                while(!ScoreIconsReady(scores) && Time.realtimeSinceStartup<iconsUntil)yield return null;
                                SimulationCheck(ScoreIconsReady(scores),"Missing equipment icons on the final scoreboard");
                                yield return null;
                                yield return new WaitForEndOfFrame();
                                SaveFrontFrame(folder,"natural-finish");
                            }
                            sawWinner=true;
                        }
                        previousTx+=nativeRoom.SentBytes;previousRx+=nativeRoom.ReceivedBytes;
                        completed+=elapsed;simulated+=tick;
                        break;
                    }
                }
                finally
                {
                    var trace=stallTrace;stallTrace=null;
                    trace?.Save(folder,game,localMatch);
                    foreach(var c in clients)c?.Dispose();
                    CloseLocal();
                    soakRecordingRoot=null;
                }
                if(replay!=null)
                {
                    // Release the live VM before decoding the recording in a fresh one.
                    foreach(int _ in replay.Verify(game))yield return null;
                }
                yield return null;
            }
            if(hexSoak)
            {
                SimulationCheck(privateFrames>0 && (seconds<=32 || publicFrames>0),"Expected both seat-specific and post-pick snapshots");
                Debug.Log($"HEX_SOAK_PASS private={privateFrames} public={publicFrames}");
            }
            metrics.Save(folder);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "ROOM_SOAK_PASS games={0} activeSeconds={1:F2} simSeconds={2:F2} checks={3} hostTx={4} hostRx={5}",
                game,completed,simulated,checks,previousTx,previousRx));
        }
    }
}
#endif
