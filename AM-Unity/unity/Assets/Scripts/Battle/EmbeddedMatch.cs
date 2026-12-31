using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace AshLan
{
    [Serializable] public class AimShape {public string shape,color;public float range,radius,angle;}
    [Serializable] public class ContentEntry
    {
        public string id, name, role, active, category, group, desc;
        public string LobbyName=>id=="patriot"?"（测试）爱国者":name;
        // Display text only. Swire's personal coins are a separate resource.
        internal static string Currency(string text)=>text?.Replace("龙门币","源石锭").Replace("击杀金币","击杀源石锭");
        [NonSerialized] public string search, art;
        [NonSerialized] public bool isNew;
        [NonSerialized] public ContentEntry[] forms;
        [NonSerialized] public float nearlShieldP0;
        public bool unique;
        public string[] build;
        public int cost, teamSize;
        public bool unavailable;
        public string[] skills, skillDescriptions, talents, recommended;
        public string fourthDescription;
        public AimShape[] aim;
    }
    [Serializable] public class MatchCatalog { public ContentEntry[] heroes, maps, items; [NonSerialized] public ContentEntry[] cards; }
    [Serializable] public class MatchOptions
    {
        public string map = "prts-duel149h", hero = "chen", team = "A";
        public string[] summons = {"flash","heal"};
        public bool training,trial,dukeTrial,dukeTrialUnlocked,unlocked,record,draft,grandSanctuary,hexMode;
        public Seat[] seats;
        public bool noLeaders;
        public string[] scrim;
#if UNITY_STANDALONE_WIN
        public string trialCode35;
#endif
    }

    internal static class Scrim
    {
        internal static readonly string[] Heroes = {
            "chen","gladiia","eyja","exusiai","saria",
            "ulpian","texas2","logos","schwarz","haruka"
        };
        internal static bool HasSeat(string team,string hero)
        {
            int index=Array.IndexOf(Heroes,hero);
            return index>=0 && (index<5?"A":"E")==team;
        }
        internal static void Pick(MatchOptions options,int index)
        {
            options.scrim=Heroes;
            options.team=index<5?"A":"E";
            options.hero=Heroes[index];
            options.training=options.draft=options.trial=false;
            options.summons=new[]{"flash",index%5==1?"smite":"heal"};
            if(options.map!="summoners-rift-14-1")options.map="sanctuary-forest-185";
        }
    }

    public sealed class EmbeddedMatch : IDisposable
    {
        [DllImport("PapiV8", CallingConvention=CallingConvention.Cdecl)] static extern int GetV8PapiVersion();
        [DllImport("PapiV8", CallingConvention=CallingConvention.Cdecl)] static extern IntPtr GetV8FFIApi();
        [DllImport("PapiV8", CallingConvention=CallingConvention.Cdecl)] static extern IntPtr CreateV8PapiEnvRef();
        [DllImport("PapiV8", CallingConvention=CallingConvention.Cdecl)] static extern void DestroyV8PapiEnvRef(IntPtr env);
        [DllImport("ashmatch", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr ash_open(IntPtr api,IntPtr env,int version);
        [DllImport("ashmatch", CallingConvention = CallingConvention.Cdecl)] static extern void ash_close(IntPtr vm);
        [DllImport("ashmatch", CallingConvention = CallingConvention.Cdecl)]
        static extern int ash_run(IntPtr vm, string entry, byte[] data, int size, out IntPtr text, out int length);

        IntPtr vm,env;
        public MatchCatalog Catalog { get; private set; }

        readonly MatchThread owner;
        bool disposed;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        bool soloReady87;
        bool contractsReady35;
#endif
        string BeginEntry87(bool solo)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(solo && soloReady87)return "ashBeginSolo87";
#endif
            return "ashBegin";
        }
        public bool CanSchedule => owner!=null && !disposed;

        readonly LocalSnapshotDecoder frames = new LocalSnapshotDecoder();
        internal Task Ready { get; }

        public EmbeddedMatch() : this(false) {}
        public EmbeddedMatch(bool dedicated) : this(dedicated, false) {}

        internal EmbeddedMatch(bool dedicated, bool defer) : this(dedicated, defer, null) {}

        internal EmbeddedMatch(bool dedicated, bool defer, byte[] settings)
        {
            try
            {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                if(dedicated)owner=new MatchThread();
#endif
                // Read TextAssets only on the main thread. Menu deployments reuse
                // the immutable UTF-8 payload prepared during catalog validation.
                var core=Resource("Match/Core").bytes;
                var draft=Resource("Match/Draft").bytes;
                var studio=Resource("Match/Studio").bytes;
                var bridge=Resource("LocalMatch.js").bytes;
                var config=settings??Resource("Match/Config").bytes;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-combatParitySmoke")>=0)
                {
                    using var sha=System.Security.Cryptography.SHA256.Create();
                    string Digest(byte[] bytes)=>BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
                    void Trace(string name,byte[] bytes)=>Debug.Log($"MATCH_LOADED {name} sha256={Digest(bytes)}");
                    Trace("Core",core);
                    Trace("Draft",draft);
                    Trace("Studio",studio);
                    Trace("LocalMatch.js",bridge);
                    Trace("Config",settings==null?config:Resource("Match/Config").bytes);
                    Debug.Log("MATCH_CATALOG sha256="+Digest(config));
                }
#endif
                bool Initialize()
                {
                    OpenVM();
                    Call(null, "var module={exports:{}};");
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                    var reviewed=core;
                    core=OpeningCompile.Prepare87(reviewed,owner!=null,out soloReady87);
                    if(soloReady87&&owner!=null)
                    {
                        try{core=TrialCore35.Prepare(core);contractsReady35=true;}
                        catch(Exception e){Debug.LogWarning("CC35 disabled: "+e.Message);}
                    }
                    if(!soloReady87)Debug.LogWarning("SOLO87_DISABLED Core verification failed. Using the unmodified rules.");
                    if(owner!=null && !ReferenceEquals(core,reviewed))Debug.Log("OPENING_COMPILE_PASS functions=117");
#elif UNITY_STANDALONE_WIN
                    if(owner!=null)
                    {
                        var original=core;
                        core=OpeningCompile.Prepare(original);
                        if(core!=original)Debug.Log("OPENING_COMPILE_PASS functions=117");
                    }
#endif
                    CallUtf8(null,core,core.Length);
                    CallUtf8(null,draft,draft.Length);
                    CallUtf8(null,studio,studio.Length);
                    CallUtf8(null,bridge,bridge.Length);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                    if(soloReady87)Call(null,SpringRules125.Source);
                    if(soloReady87)Call(null,FormationVisual257E.Source);
                    if(soloReady87)Call(null,EpicCombat258.Source);
                    if(soloReady87)Call(null,NearlProjection258.Source);
                    if(contractsReady35)Call(null,TrialCore35.Source);
#endif
                    Call(null,PatriotRules.Source);
            Catalog=JsonUtility.FromJson<MatchCatalog>(CallUtf8("ashCatalog",config,config.Length));
                    foreach(var item in Catalog.items)item.desc=ContentEntry.Currency(item.desc);
                    return true;
                }
#if UNITY_EDITOR
                if(owner!=null)UnityEditor.AssemblyReloadEvents.beforeAssemblyReload+=Dispose;
#endif
                if(owner!=null)Ready=owner.Submit(Initialize);
                else { Initialize(); Ready=Task.CompletedTask; }
                if(!defer)Ready.GetAwaiter().GetResult();
            }
            catch { Dispose(); throw; }
        }

        internal Task<(MapData map, Snapshot view)> ScheduleBegin(MatchOptions options,bool solo87=false,byte[] standard92=null)
        {
            // Capture menu choices on the main thread before crossing the VM queue.
            var json=JsonUtility.ToJson(options);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            bool signed35=solo87&&options.trial&&!string.IsNullOrEmpty(options.trialCode35);
#endif
            return owner.Submit(()=>
            {
                string reply;
                string entry=BeginEntry87(solo87);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if(signed35)
                {
                    if(!contractsReady35||standard92!=null)throw new InvalidOperationException("本次合约战斗校验失败，已取消入场");
                    entry="ashBeginContract35";
                }
#endif
#if UNITY_STANDALONE_WIN
                if(standard92!=null)
                {
                    if(!solo87 || !Sanctuary92.Review)throw Sanctuary92.Damaged();
                    var bytes=Sanctuary92.Envelope(json,standard92);
                    reply=CallUtf8(entry=="ashBeginSolo87"?"ashBeginStandardSolo92":"ashBeginStandard92",bytes,bytes.Length-1);
                }
                else
#endif
                reply=Call(entry,json);
                var map=JsonUtility.FromJson<Config>(reply).map;
                // Seed the same decoder used for the first live tick while the
                // deployment screen is up. Zero steps cannot advance the match.
                var view=frames.Decode(CallUtf8("ashDeltaStep",ShortSteps[0],1))
                    ?? throw new InvalidOperationException("Missing initial battle snapshot");
                return (map, view);
            });
        }

        bool OpenVM()
        {
            env=CreateV8PapiEnvRef();
            vm=ash_open(GetV8FFIApi(),env,GetV8PapiVersion());
            if(vm==IntPtr.Zero)throw new InvalidOperationException("V8 initialization or PESAPI version mismatch");
            return true;
        }

        // Snapshot consists of plain serializable data, with no Unity objects.
        // Decode it here so polling a ready result never parses a frame on Update.
        // Optional Windows soak probe. Keep networking separate from the
        // recording work, while retaining both in the total worker duration.
        internal Action<int,double,double,double> MeasureStep { get; set; }
#if UNITY_STANDALONE_WIN
        // One-shot probe in the same clock domain as MeasureStep. The VM leg
        // includes JS serialization and the UTF-8 transfer back to managed code.
        internal Action<double,double> MeasureOpening { get; set; }
#endif
        internal Action<int> ArchiveStep { get; set; }
        internal Task<Snapshot> ScheduleStep(int count,Action drain) => owner.Submit(()=>
        {
            if((uint)count>=ShortSteps.Length)throw new ArgumentOutOfRangeException(nameof(count));
            var measure=MeasureStep;
            bool timing=measure!=null;
#if UNITY_STANDALONE_WIN
            var probe=MeasureOpening;
            timing|=probe!=null;
#endif
            long start=!timing?0:System.Diagnostics.Stopwatch.GetTimestamp();
            // Both the delta baseline and its decoder live on the VM owner thread.
            var wire=CallUtf8("ashDeltaStep",ShortSteps[count],1);
#if UNITY_STANDALONE_WIN
            long returned=probe==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            var view=frames.Decode(wire);
            if(view==null)
                view=frames.Decode(CallUtf8("ashDeltaStep",ShortSteps[0],1))
                    ?? throw new InvalidOperationException("Incomplete local battle snapshot");
            long decoded=!timing?0:System.Diagnostics.Stopwatch.GetTimestamp();
            drain?.Invoke();
            long published=measure==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
            ArchiveStep?.Invoke(Math.Max(1,count));
            if(measure!=null)
            {
                const double ms=1000.0;
                double scale=ms/System.Diagnostics.Stopwatch.Frequency;
                measure(count,(decoded-start)*scale,(published-decoded)*scale,
                    (System.Diagnostics.Stopwatch.GetTimestamp()-published)*scale);
            }
#if UNITY_STANDALONE_WIN
            if(probe!=null)
            {
                MeasureOpening=null;
                double scale=1000.0/System.Diagnostics.Stopwatch.Frequency;
                probe((returned-start)*scale,(decoded-returned)*scale);
            }
#endif
            return view;
        });
        internal Task<bool> ScheduleOrder(string json) => owner.Submit(()=>Order(json));

        internal Task<bool> ScheduleRemoteOrder(string player,BattleOrder order) =>
            owner.Submit(()=>RemoteOrder(player,order));

        static TextAsset Resource(string path) => Resources.Load<TextAsset>(path)
            ?? throw new InvalidOperationException("Missing match resource " + path);

        public MapData Begin(MatchOptions options) => BeginWithProfile87(options,false);
        internal MapData BeginWithProfile87(MatchOptions options,bool solo87) =>
            JsonUtility.FromJson<Config>(Call(BeginEntry87(solo87), JsonUtility.ToJson(options))).map;
        // A rendered frame usually advances zero to five fixed ticks.
        static readonly byte[][] ShortSteps = Array.ConvertAll(new[]{"0","1","2","3","4","5"}, Encoding.UTF8.GetBytes);
        public Snapshot Step(int count)
        {
            string frame=(uint)count<ShortSteps.Length
                ? CallUtf8("ashStep", ShortSteps[count], 1)
                : Call("ashStep", count.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return JsonUtility.FromJson<Snapshot>(frame);
        }
        public bool Order(string json) => Call("ashOrder", json) == "ok";
        public MapData Map(string key) => JsonUtility.FromJson<Config>(Call("ashMap",Quote(key))).map;
        public Packet WebPacket(string json) => JsonUtility.FromJson<Packet>(Call("ashNetworkPacket",json));
        public Snapshot GuestSnapshot(string json) =>
            json.IndexOf("\"audioSlot\"",StringComparison.Ordinal)>=0 ||
            json.IndexOf("\"events\":[]",StringComparison.Ordinal)>=0
                ? NetworkProjection.Native(json)
                : JsonUtility.FromJson<Snapshot>(Call("ashNetworkSnapshot",json));
        public string TeamView(string team) => Call("ashTeamView",Quote(team));
        internal string UnityTeamView(string team) => Call("ashUnityTeamView",Quote(team));
        internal string UnityPublic(string team) => Call("ashUnityPublic",Quote(team));
        internal string UnityDelivery(string team,string player) =>
            Call("ashUnityDelivery","{\"team\":"+Quote(team)+",\"player\":"+Quote(player)+"}");
        internal string UnitySeatView(string team,string player) =>
            Call("ashUnitySeatView","{\"team\":"+Quote(team)+",\"player\":"+Quote(player)+"}");
        public bool RemoteOrder(string player,BattleOrder order) =>
            Call("ashRemoteOrder","{\"player\":"+Quote(player)+",\"order\":"+order.CommandJson()+"}")=="ok";
        public void Reconnect(string player) => Call("ashReconnect",Quote(player));
        public void Disconnect(string player) => Call("ashDisconnect",Quote(player));
        public string DrainReplay() => Call("ashDrainReplay","null");
        internal string DrainReplayPart(int budget) => CallUtf8("ashDrainReplayPart",ShortSteps[budget],1);
        public string FinishReplay() => Call("ashFinishReplay","null");
        public ContentEntry UnlockedHero(string hero="theresis")=>JsonUtility.FromJson<ContentEntry>(Call("ashUnlockedHero",Quote(hero)));
#if UNITY_STANDALONE_WIN
        internal string BeginSoloDraft110(MatchOptions options)=>Call("ashStartSoloDraft110",JsonUtility.ToJson(options));
        internal string ChooseLane110(string draftId,string lane)=>
            Call("ashSetSoloLane110","{\"id\":"+Quote(draftId)+",\"lane\":"+Quote(lane)+"}");
#endif
        public string BeginDraft(MatchOptions options)=>Call("ashStartDraft",JsonUtility.ToJson(options));
        public string DraftUpdate(string input)=>Call("ashDraftUpdate",input);
        public string EditMap(string key)=>Call("ashEditMap",Quote(key));
        public ContentEntry RegisterMap(string raw)
        {
            var entry=JsonUtility.FromJson<ContentEntry>(Call("ashValidateMap",raw));
            var maps=new System.Collections.Generic.List<ContentEntry>(Catalog.maps);
            int i=maps.FindIndex(m=>m.id==entry.id);
            if(i<0)maps.Add(entry);else maps[i]=entry;
            Catalog.maps=maps.ToArray();return entry;
        }
        public string ReadLayer(string key)=>Call("ashLayer",Quote(key));
        public string ReplaceLayer(string key,string json)=>Call("ashReplaceLayer","{\"key\":"+Quote(key)+",\"value\":"+json+"}");
        public string RestoreMap(string json)=>Call("ashRestoreMap",json);
        public string MapHandles(string category)=>Call("ashMapHandles",Quote(category));
        public string MoveHandle(string json)=>Call("ashMoveHandle",json);
        public MapData OpenReplay(string json) => JsonUtility.FromJson<Config>(Call("ashOpenReplay",json)).map;
        public void ReadChunk(string json) => Call("ashReadChunk",json);
        // Restore the exact 20 Hz time only for float representations of fixed ticks.
        // Keep the playhead free and use the same boundary for continuous de-duplication.
        static double ReplayInstant(float seconds)
        {
            double tick = Math.Round((double)seconds * 20d) / 20d;
            if ((float)tick == seconds) return tick;
            // Release 2.5.4 offline starts with tick(.001), then ticks at 20 Hz.
            // Only repair an exact float slot missed by ashReplayFrame (1e-5 s).
            // Preserve free seeks and the six-second event window elsewhere.
            double offlineTick = tick + .001d;
            return (float)offlineTick == seconds && seconds + 1e-5d < offlineTick ? offlineTick : seconds;
        }
        [Serializable] class ReplayRequest {public double time,previous;public string team;}
        public Snapshot ReplayFrame(float time,string team="all",float previous=-1)
        {
            var query=new ReplayRequest{time=ReplayInstant(time),previous=ReplayInstant(previous),team=team};
            string frame=Call("ashReplayFrame",JsonUtility.ToJson(query));
            return frame.Length==0?null:JsonUtility.FromJson<Snapshot>(frame);
        }
        // This interface only accepts internal ASCII map keys, team codes and seat IDs.
        static string Quote(string value) => "\""+value.Replace("\\","\\\\").Replace("\"","\\\"")+"\"";

        string Call(string entry, string input)
        {
            int length = Encoding.UTF8.GetByteCount(input);
            var bytes = new byte[length+1];
            Encoding.UTF8.GetBytes(input,0,input.Length,bytes,0);
            return CallUtf8(entry,bytes,length);
        }

        string CallUtf8(string entry, byte[] bytes, int length)
        {
            if(owner!=null && !owner.IsOwner)
                return owner.Invoke(()=>CallUtf8(entry,bytes,length));
            if(vm==IntPtr.Zero)throw new ObjectDisposedException(nameof(EmbeddedMatch));
            int success = ash_run(vm,entry,bytes,length,out var result,out int size);
            // ash_run owns this UTF-8 buffer until the next call on this match VM.
            string text = size==0 ? string.Empty : Marshal.PtrToStringUTF8(result,size);
            if (success == 0) throw new InvalidOperationException((entry ?? "Script") + ": " + text);
            return text;
        }

        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
#if UNITY_EDITOR
            if(owner!=null)UnityEditor.AssemblyReloadEvents.beforeAssemblyReload-=Dispose;
#endif
            if(owner==null){CloseVM();return;}
            // FIFO guarantees pending orders and the last tick finish before ash_close.
            try { owner.Invoke(CloseVM); }
            finally { owner.Dispose(); }
        }

        bool CloseVM()
        {
            if(vm!=IntPtr.Zero)ash_close(vm);
            vm = IntPtr.Zero;
            if(env!=IntPtr.Zero)DestroyV8PapiEnvRef(env);
            env=IntPtr.Zero;
            return true;
        }
    }
}
