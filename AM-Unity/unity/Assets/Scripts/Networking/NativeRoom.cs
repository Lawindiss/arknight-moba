using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace AshLan
{
    // Room control and battle orders are reliable FIFO frames. A slow guest only
    // needs its newest full team snapshot, so keep at most one waiting snapshot.
    [Serializable] public class RoomMessage
    {
        public string type,player,team,hero,map,view,error,ticket,name;
        public bool unlocked,dukeTrialUnlocked,packedSnapshots,fixedTeams,hexMode,hexCapable;
        public int modeRevision;
        public bool leaderRuleCapable,noLeaders,draftEnabled,notReady;
        // Local handshake result only. A packet cannot opt into map reuse.
        [NonSerialized] public bool resumed;
        [NonSerialized] internal Snapshot decoded;
        [NonSerialized] internal MapData decodedBoard;
        public int roomProtocol,orderSequence,snapshotSequence;
        public string[] summons;
        public Seat[] seats;
        public BattleOrder order;
    }

    public sealed partial class NativeRoom : IDisposable
    {
        public const int Port=48787;
        public const int DuelPort=48788;
        public const string DuelProtocol="ash-csharp-duel-v2";
        public const string LaneDuelProtocol="ash-csharp-lane-v2";
        internal string TrainingProtocol { get; }
        // Missing on legacy JSON peers. New framing is enabled only after
        // both sides opt in and the host confirms it in the welcome message.
        const int NumberedProtocol=1;
        // Count completed stream I/O, including four-byte frame headers.
        // Counters belong to the room and survive guest socket replacement.
        long sentBytes,receivedBytes;
        public long SentBytes => Interlocked.Read(ref sentBytes);
        public long ReceivedBytes => Interlocked.Read(ref receivedBytes);
        readonly bool trainingDuel;
        // Match tests can bind a private, OS-assigned loopback port. Keep
        // the effective port on the room through every socket replacement.
        public int RoomPort { get; }
#if UNITY_EDITOR && UNITY_STANDALONE_WIN
        // The resilience test used to read directly from the socket. Keep
        // the async reader its sole consumer and intercept one complete body
        // after TCP framing, before coalescing, decompression or dispatch.
        TaskCompletionSource<byte[]> omitted;
        public Task<byte[]> OmitOneSnapshotForTest()
        {
            var latch=new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
            if(Host || !Playing || Interlocked.CompareExchange(ref omitted,latch,null)!=null)
                throw new InvalidOperationException("Expected a playing guest");
            return latch.Task;
        }
#endif
        sealed class Peer : IDisposable
        {
            public readonly TcpClient socket;
            readonly NativeRoom owner;
            readonly Queue<byte[]> reliable=new Queue<byte[]>();
            readonly byte[] header=new byte[4];
            byte[] body,latest;
            int offset;
            public string id;
            public float lastSeen,windowStart,nextMapPing;
            public int frameCount;
            readonly NetworkStream stream;
            readonly object gate=new object();
            bool writing,closed;
            volatile Exception writeError;
            public bool packedSnapshots,numbered,hexCapable,leaderRuleCapable;
            public bool resumingPlay;
            public float nextRecovery;

            public Peer(TcpClient socket,NativeRoom owner)
            {
                this.socket=socket;
                this.owner=owner;
                socket.NoDelay=true;
                stream=socket.GetStream();
                lastSeen=Time.realtimeSinceStartup;
            }

            public void Send(RoomMessage message) => SendFrame(RoomFrames.Json(message),false);

            // Start the first write at the input/tick boundary. Neither it nor
            // subsequent writes have to wait for the next rendered frame.
            public void SendFrame(byte[] frame,bool snapshot)
            {
                lock(gate)
                {
                    if(closed || writeError!=null)return;
                    if(writing)
                    {
                        if(snapshot)latest=frame;
                        else if(reliable.Count<64)reliable.Enqueue(frame);
                        else writeError=new IOException("Peer queue is full");
                        return;
                    }
                    writing=true;
                }
                _=WriteFrames(frame);
            }

            async Task WriteFrames(byte[] frame)
            {
                try
                {
                    while(true)
                    {
                        await stream.WriteAsync(frame,0,frame.Length).ConfigureAwait(false);
                        Interlocked.Add(ref owner.sentBytes,frame.Length);
                        lock(gate)
                        {
                            if(closed || writeError!=null)return;
                            if(reliable.Count>0)frame=reliable.Dequeue();
                            else if(latest!=null){frame=latest;latest=null;}
                            else{writing=false;return;}
                        }
                    }
                }
                catch(Exception error){writeError=error;}
            }

#if UNITY_STANDALONE_WIN
            // Only a confirmed PC guest reads ahead. One pending batch per socket,
            // containing at most the newest full view and a following FIFO barrier.
            // A replaced socket can never call Handle on its successor.
            sealed class Batch
            {
                public RoomMessage snapshot,control;
                public int count;
                public Exception error;
            }
            Task<Batch> incoming;

            async Task<Batch> ReadGuest(int applied,bool allowEqual)
            {
                var result=new Batch();
                try
                {
                    byte[] next=null;
                    for(int i=0;next==null || i<32 && socket.Available>0;i++)
                    {
                        var buffer=body??header;
                        int remaining=buffer.Length-offset;
                        int count=await stream.ReadAsync(buffer,offset,remaining).ConfigureAwait(false);
                        if(count<=0)throw new EndOfStreamException();
                        Interlocked.Add(ref owner.receivedBytes,count);
                        offset+=count;
                        if(offset<buffer.Length)continue;
                        offset=0;
                        if(body==null)
                        {
                            int size=RoomFrames.Size(header);
                            if(size<2 || size>RoomFrames.MaxSnapshot)throw new InvalidDataException("Invalid room frame");
                            body=new byte[size];continue;
                        }
                        byte[] packet=body;body=null;
                        if(++result.count>100)throw new InvalidDataException("Command rate");
                        if(!RoomFrames.IsPacked(packet))
                        {
                            var msg=RoomFrames.Read(packet,true);
                            if(msg.type=="start" && !string.IsNullOrEmpty(msg.view))
                                msg.decodedBoard=JsonUtility.FromJson<Config>(msg.view).map;
                            result.control=msg;
                            break;
                        }
                        int seq=RoomFrames.Sequence(packet);
#if UNITY_EDITOR
                        var omit=Interlocked.Exchange(ref owner.omitted,null);
                        if(omit!=null){omit.SetResult(packet);break;}
#endif
                        if(seq<applied || seq==applied && !allowEqual)
                        {
                            if(next==null && socket.Available==0)break;
                            continue;
                        }
                        if(next==null || seq>=RoomFrames.Sequence(next))next=packet;
                    }
                    if(next!=null)
                    {
                        result.snapshot=RoomFrames.Read(next,true);
                        result.snapshot.decoded=NetworkProjection.Native(result.snapshot.view);
                    }
                }
                catch(Exception e){result.error=e;}
                return result;
            }

            void PumpGuest(NativeRoom room)
            {
                if(incoming!=null)
                {
                    if(!incoming.IsCompleted)return;
                    var batch=incoming.GetAwaiter().GetResult();
                    incoming=null;
                    if(batch.error!=null)throw new IOException("Guest read failed",batch.error);
                    float now=Time.realtimeSinceStartup;
                    if(now-windowStart>=1){windowStart=now;frameCount=0;}
                    frameCount+=batch.count;
                    if(frameCount>100)throw new InvalidDataException("Command rate");
                    lastSeen=now;
                    if(batch.snapshot!=null)room.Handle(this,batch.snapshot);
                    if(batch.control!=null)room.Handle(this,batch.control);
                }
                if(closed)return;
                int applied=room.receivedSnapshot;
                bool allowEqual=resumingPlay;
                // Even buffered reads can finish synchronously on Mono. Run
                // inflate and plain-data decoding off the Unity thread either way.
                incoming=Task.Run(()=>ReadGuest(applied,allowEqual));
            }
#endif
            public void Pump(NativeRoom room)
            {
                if(writeError!=null)throw new IOException("Peer write failed",writeError);
#if UNITY_STANDALONE_WIN
                if(!room.Host && numbered && !room.trainingDuel){PumpGuest(room);return;}
#endif
                if(socket.Client.Poll(0,SelectMode.SelectRead) && socket.Available==0)throw new EndOfStreamException();
                bool host=room.Host;
                int limit=host?RoomFrames.MaxOrder:RoomFrames.MaxSnapshot;
                byte[] newest=null;
                for(int i=0;i<32 && socket.Available>0;i++)
                {
                    var buffer=body??header;
                    int n=stream.Read(buffer,offset,Math.Min(socket.Available,buffer.Length-offset));
                    if(n<=0)throw new EndOfStreamException();
                    Interlocked.Add(ref owner.receivedBytes,n);
                    offset+=n;
                    if(offset!=buffer.Length)continue;
                    offset=0;
                    if(body==null)
                    {
                        int size=RoomFrames.Size(header);
                        if(size<2||size>limit)throw new InvalidDataException("Invalid room frame");
                        body=new byte[size];
                    }
                    else
                    {
                        float now=Time.realtimeSinceStartup;
                        if(now-windowStart>=1){windowStart=now;frameCount=0;}
                        if(++frameCount>100)throw new InvalidDataException("Command rate");
                        // Skip obsolete full snapshots before inflation and
                        // JSON decoding. A control frame is an ordering barrier.
                        var wire=body;
                        body=null;lastSeen=now;
                        if(!host && RoomFrames.IsPacked(wire))
                        {
                            int sequence=RoomFrames.Sequence(wire);
                            if(numbered && (sequence<room.receivedSnapshot || sequence==room.receivedSnapshot && !resumingPlay))continue;
                            if(newest==null || sequence>=RoomFrames.Sequence(newest))newest=wire;
                            continue;
                        }
                        if(newest!=null){room.Handle(this,RoomFrames.Read(newest,true));newest=null;}
                        room.Handle(this,RoomFrames.Read(wire,!host));
#if UNITY_STANDALONE_WIN
                        if(!host && numbered && !room.trainingDuel){PumpGuest(room);return;}
#endif
                    }
                }
                if(newest!=null)room.Handle(this,RoomFrames.Read(newest,true));
            }
            public void Dispose()
            {
                lock(gate){closed=true;latest=null;reliable.Clear();}
                socket.Close();
            }
        }

        // The main thread rebuilds recipients only when membership changes.
        // The VM thread can then publish without enumerating mutable lobby data.
        sealed class Audience
        {
            public string team,privateSeat;
            public LatestView privateView;
            public Peer[] packed,legacy;
            public bool numbered;
        }

        // Retain exactly one complete compressed view per team. A guest can
        // request a missed last frame even after the match clock has stopped.
        sealed class LatestView
        {
            public int sequence;
            public byte[] packet;
        }
        readonly LatestView allyView=new LatestView(),enemyView=new LatestView();
        LatestView ViewFor(string team) => team=="A"?allyView:team=="E"?enemyView:
            throw new InvalidDataException("Unknown room team");

        volatile Audience[] recipients=Array.Empty<Audience>();

        void RefreshRecipients()
        {
            // Current PC clients share the public team frame except while receiving
            // a private offer or brush status. Recovery must use the same audience.
            bool Private(Peer p)=>HexMode || !trainingDuel && p.numbered;
            var seatsOnly=peers.Where(p=>p.id!=null && Private(p)).Select(p=>new Audience {
                team=seats.Find(s=>s.id==p.id).team,privateSeat=p.id,privateView=PrivateView(p.id),
                packed=new[]{p},legacy=Array.Empty<Peer>(),numbered=true
            });
            recipients=seatsOnly.Concat(peers.Where(p=>p.id!=null && !Private(p))
                .GroupBy(p=>seats.Find(s=>s.id==p.id).team)
                .Select(g=>new Audience {
                    team=g.Key,packed=g.Where(p=>p.packedSnapshots).ToArray(),
                    legacy=g.Where(p=>!p.packedSnapshots).ToArray(),
                    numbered=g.Any(p=>p.numbered)
                })).ToArray();
        }

        readonly List<Peer> peers=new List<Peer>();
        readonly List<Seat> seats=new List<Seat>();
        readonly MatchOptions choice;
        readonly MatchCatalog catalog;
        TcpListener listener;
        TcpClient joining;
        Task connection;
        readonly Dictionary<string,string> tickets=new Dictionary<string,string>();
        // A command belongs to a seat, not a socket. Keep the high-water mark
        // alongside the ticket across reconnects, including rejected gameplay.
        readonly Dictionary<string,int> lastOrders=new Dictionary<string,int>();
        int sentOrder,receivedSnapshot;
        float lastSnapshotAt;
        readonly string address,guestName;
        string ticket,customMap,lastDraft;
        float retryAt,retryDeadline;
        public bool Reconnecting => retryDeadline>0;
        public Action<string> RestoredSeat;
        internal Func<EmbeddedMatch> MatchForResume;
        int nextSeat;
        float lastPing,joinTime;
        public string PlayerId {get; private set;}
        public string Map {get; private set;}
        public bool Host => listener!=null;
        public bool Playing {get;private set;}
        public bool Drafting {get;private set;}
        public bool FixedTeams {get;private set;}
        public Seat[] Seats => seats.ToArray();
        public Action<RoomMessage> Received;
        public Action<string> LostSeat;
        internal Action<Exception> RejectedConnection { get; set; }

        public NativeRoom(MatchOptions choice,MatchCatalog catalog,bool host,string address,string alias=null,
            bool trainingDuel=false,bool loopbackOnly=false,int loopbackPort=-1,bool laneDuel=false)
        {
            this.trainingDuel=trainingDuel;
            TrainingProtocol=laneDuel?LaneDuelProtocol:DuelProtocol;
            if(loopbackPort < -1 || loopbackPort > IPEndPoint.MaxPort ||
                (loopbackPort>=0 && !loopbackOnly) || (!host && loopbackPort==0))
                throw new ArgumentOutOfRangeException(nameof(loopbackPort));
            if(loopbackOnly && !host && address!=IPAddress.Loopback.ToString())
                throw new ArgumentException("Loopback guest must use 127.0.0.1",nameof(address));
            RoomPort=loopbackPort>=0 ? loopbackPort : trainingDuel ? DuelPort : Port;
            this.choice=choice;this.catalog=catalog;this.address=address;
            try
            {
                if(host)
                {
                    if((choice.hero=="theresis" && !choice.unlocked) || (choice.hero=="duke234" && !choice.dukeTrialUnlocked))
                        throw new InvalidOperationException("请先通过对应首领的试炼");
                    Map=choice.map;PlayerId="local";
                    NoLeaders=choice.noLeaders && !trainingDuel;
                    if(RoomLeaders.Excluded(NoLeaders,choice.hero))
                        choice.hero=FreeOrdinaryHero(choice.team,null);
                    HexMode=choice.hexMode=CanUseHex && choice.hexMode;
                    FixedTeams=choice.scrim?.Length==10 && !choice.draft && !trainingDuel;
                    listener=new TcpListener(loopbackOnly?IPAddress.Loopback:IPAddress.Any,RoomPort);
                    listener.Start(10);
                    RoomPort=((IPEndPoint)listener.LocalEndpoint).Port;
                    seats.Add(new Seat {id=PlayerId,name=LanClient.RoomAlias(alias,"Host"),team=choice.team,hero=choice.hero,summons=choice.summons,ready=true,theresisTrialUnlocked=choice.unlocked,dukeTrialUnlocked=choice.dukeTrialUnlocked});
                }
                else
                {
                    guestName=LanClient.RoomAlias(alias,null);
                    joining=new TcpClient();joinTime=Time.realtimeSinceStartup;
                    connection=joining.ConnectAsync(address,RoomPort);
                }
            }catch{Dispose();throw;}
        }

        public void Pump()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(pairReadUntil>0 && Time.realtimeSinceStartup<pairReadUntil)return;
#endif
            if(Host && listener.Pending())
            {
                var socket=listener.AcceptTcpClient();
                if(peers.Count<10)peers.Add(new Peer(socket,this));else socket.Close();
            }
            if(Reconnecting && Time.realtimeSinceStartup>retryDeadline)throw new TimeoutException("房主连接超时");
            if(Reconnecting && connection==null && peers.Count==0 && Time.realtimeSinceStartup>=retryAt)
            {
                joining=new TcpClient();joinTime=Time.realtimeSinceStartup;connection=joining.ConnectAsync(address,RoomPort);
            }
            if(connection!=null)
            {
                if(Reconnecting && (connection.IsFaulted || Time.realtimeSinceStartup-joinTime>6))
                {joining.Close();joining=null;connection=null;retryAt=Time.realtimeSinceStartup+1;return;}
                if(Time.realtimeSinceStartup-joinTime>8)throw new TimeoutException("Host connection timed out");
                if(connection.IsCompleted)
                {
                    connection.GetAwaiter().GetResult();
                    var peer=new Peer(joining,this);
                    joining=null;connection=null;peers.Add(peer);
                    peer.Send(new RoomMessage {type=Reconnecting?"resume":"join",name=Reconnecting?null:guestName,
                        map=trainingDuel?TrainingProtocol:null,hexCapable=!trainingDuel,leaderRuleCapable=!trainingDuel,
                        packedSnapshots=true,roomProtocol=NumberedProtocol,ticket=ticket,hero=choice.hero,team=choice.team,summons=choice.summons,unlocked=choice.unlocked,dukeTrialUnlocked=choice.dukeTrialUnlocked});
                }
            }
            if(Time.realtimeSinceStartup-lastPing>3)
            {
                lastPing=Time.realtimeSinceStartup;
                if(!Host && Playing && !Reconnecting && peers.Count>0 && peers[0].numbered && lastPing-lastSnapshotAt>1)
                    peers[0].Send(new RoomMessage{type="resync",snapshotSequence=receivedSnapshot});
                else Broadcast(new RoomMessage{type="ping"});
            }
            for(int i=peers.Count-1;i>=0;i--)
            {
                var peer=peers[i];
                try
                {
                    if(Time.realtimeSinceStartup-peer.lastSeen>30)throw new TimeoutException();
                    peer.Pump(this);
                }
                catch(Exception failure)
                {
                    peer.Dispose();peers.RemoveAt(i);
                    if(!Host)
                    {
                        if(string.IsNullOrEmpty(ticket))throw new IOException("Disconnected from host",failure);
                        if(!Reconnecting)retryDeadline=Time.realtimeSinceStartup+30;
                        retryAt=Time.realtimeSinceStartup+1;continue;
                    }
                    // Report a failed handshake to opt-in diagnostics without
                    // disclosing any seat ticket or untrusted payload to logs.
                    if(peer.id==null)RejectedConnection?.Invoke(failure);
                    if(peer.id!=null)
                    {
                        if(Playing)RefreshRecipients();
                        if(Playing || Drafting)LostSeat?.Invoke(peer.id);
                        else
                        {
                            if(peer.hexCapable && !trainingDuel)RememberLobbySeat(peer.id);
                            seats.RemoveAll(s=>s.id==peer.id);tickets.Remove(peer.id);lastOrders.Remove(peer.id);
                        }
                        Lobby();
                    }
                }
            }
        }

        void Handle(Peer p,RoomMessage m)
        {
            if(m.type=="ping")return;
            if(m.type=="mapPing")
            {
                if(!Playing || trainingDuel || m.order==null || !ValidMapPing(m.order.i,m.order.x,m.order.z))return;
                if(!Host){Received?.Invoke(m);return;}
                if(p.id==null || Time.realtimeSinceStartup<p.nextMapPing)return;
                p.nextMapPing=Time.realtimeSinceStartup+.25f;
                RelayMapPing(p.id,m.order.i,m.order.x,m.order.z);
                return;
            }
            if(!Host)
            {
                if(m.type=="welcome")
                {
                    if(Reconnecting && (m.player!=PlayerId || m.ticket!=ticket || m.map!=Map ||
                        Playing && !trainingDuel && (m.hexMode!=HexMode || m.noLeaders!=NoLeaders)))
                        throw new InvalidDataException("Room continuity lost");
                    p.numbered=m.roomProtocol>=NumberedProtocol;
                    p.resumingPlay=Reconnecting && Playing && !trainingDuel && p.numbered;
                    PlayerId=m.player;Map=m.map;FixedTeams=m.fixedTeams;ticket=m.ticket;
                    if(!p.resumingPlay)retryDeadline=0;
                    ApplyRoomMode(m);
                    if(p.numbered)sentOrder=Math.Max(sentOrder,m.orderSequence);
                }
                if(m.type=="lobby" && m.seats!=null){ApplyRoomMode(m);seats.Clear();seats.AddRange(m.seats);}
                if(m.type=="start")
                {
                    m.resumed=p.resumingPlay && Playing && Map==m.map && HexMode==m.hexMode;
                    Map=m.map;ApplyRoomMode(m);Playing=true;
                    // Permit the exact last full frame once when the host is
                    // idle or finished. Never rewind to an earlier sequence.
                    if(!m.resumed)receivedSnapshot=0;
                    lastSnapshotAt=Time.realtimeSinceStartup;
                }
                if(m.type=="snapshot")
                {
                    if(!Playing || (p.numbered && (m.snapshotSequence<receivedSnapshot ||
                        m.snapshotSequence==receivedSnapshot && !p.resumingPlay)))return;
                    receivedSnapshot=m.snapshotSequence;lastSnapshotAt=Time.realtimeSinceStartup;
                    if(p.resumingPlay){retryDeadline=0;p.resumingPlay=false;}
                }
                if(m.type=="draft")Drafting=true;
                Received?.Invoke(m);return;
            }
            if(p.id==null)
            {
                if(trainingDuel && m.map!=TrainingProtocol)
                {
                    string mode=TrainingProtocol==LaneDuelProtocol?"兵线推塔":"无兵线";
                    p.Send(new RoomMessage{type="error",error="训练模式不匹配，请使用同一版本并选择「"+mode+"」"});
                    return;
                }
                if(trainingDuel && (!m.packedSnapshots || m.team!="E" || m.hero!="eyja"))
                    throw new InvalidDataException("Expected a C# duel guest");
                p.packedSnapshots=m.packedSnapshots;
                p.numbered=m.packedSnapshots && m.roomProtocol>=NumberedProtocol;
                p.hexCapable=p.numbered && m.hexCapable;
                p.leaderRuleCapable=p.numbered && m.leaderRuleCapable;
                if(NoLeaders && !p.leaderRuleCapable)
                {
                    p.Send(new RoomMessage{type="error",error="房主禁用了领袖，请使用支持此选项的新版客户端。"});
                    return;
                }
                if(HexMode && !p.hexCapable)
                {
                    p.Send(new RoomMessage{type="error",error="此房间已启用海克斯，请使用支持海克斯的客户端。"});
                    return;
                }
                if(m.type=="resume" && !string.IsNullOrEmpty(m.ticket))
                {
                    var id=tickets.FirstOrDefault(entry=>entry.Value==m.ticket && !peers.Any(peer=>peer.id==entry.Key)).Key;
                    if(id==null && p.hexCapable && !trainingDuel && !Playing && !Drafting)
                        id=ReclaimLobbySeat(m.ticket);
                    if(id==null || lastOrders.ContainsKey(id)!=p.numbered)throw new InvalidDataException();
                    p.id=id;
                    Welcome(p);
                    if(Playing)
                    {
                        p.Send(new RoomMessage{type="start",map=Map,hexMode=HexMode,noLeaders=NoLeaders,leaderRuleCapable=true,draftEnabled=choice.draft,modeRevision=modeRevision,view=customMap});
                        RefreshRecipients();
                        var match=MatchForResume?.Invoke();
                        if(match!=null)PublishRestored(match,p);
                        RestoredSeat?.Invoke(p.id);
                        if(match==null && p.numbered)Recover(p,0);
                    }
                    else if(Drafting)p.Send(new RoomMessage{type="draft",view=lastDraft});
                    Lobby();return;
                }
                if(m.type!="join" || Playing || Drafting)throw new InvalidDataException();
                int capacity=Math.Max(1,catalog.maps.First(m=>m.id==Map).teamSize);
                if(!FixedTeams && !trainingDuel && p.leaderRuleCapable && (m.team=="A" || m.team=="E"))
                {
                    // Two fresh clients often arrive with the same default side and operator.
                    if(seats.Count(s=>s.team==m.team)>=capacity)m.team=m.team=="A"?"E":"A";
                    if(RoomLeaders.Excluded(NoLeaders,m.hero) || seats.Any(s=>s.team==m.team && s.hero==m.hero))
                        m.hero=FreeOrdinaryHero(m.team,null);
                }
                if(FixedTeams && (!Scrim.HasSeat(m.team,m.hero) || seats.Any(s=>s.hero==m.hero)))
                {
                    p.Send(new RoomMessage{type="error",error="5v5 席位不符或已被占用，请离房后选择空闲位置。"});
                    return;
                }
                if((m.team!="A"&&m.team!="E") || (m.hero=="theresis"?!m.unlocked:m.hero=="duke234"?!m.dukeTrialUnlocked:!catalog.heroes.Any(h=>h.id==m.hero)) ||
                    seats.Count(s=>s.team==m.team)>=capacity || seats.Any(s=>s.team==m.team&&s.hero==m.hero) ||
                    m.summons==null || m.summons.Length!=2 || m.summons.Distinct().Count()!=2 ||
                    m.summons.Any(s=>!Summoners.Contains(s))) {p.Send(new RoomMessage{type="error",error="Unavailable hero, team or loadout"});return;}
                p.id="guest"+(++nextSeat);
                // Guests on the previous protocol omit name. Always validate it
                // here before displaying or forwarding the roster to other peers.
                seats.Add(new Seat {id=p.id,hero=m.hero,team=m.team,name=LanClient.RoomAlias(m.name,p.id),summons=m.summons,theresisTrialUnlocked=m.unlocked,dukeTrialUnlocked=m.dukeTrialUnlocked});
                tickets[p.id]=Guid.NewGuid().ToString("N");
                if(p.numbered)lastOrders[p.id]=0;
                Welcome(p);
                Lobby();return;
            }
            if(Playing && m.type=="resync" && p.numbered)
            {
                if(Time.realtimeSinceStartup>=p.nextRecovery && m.snapshotSequence>=0)
                {
                    p.nextRecovery=Time.realtimeSinceStartup+1;
                    Recover(p,m.snapshotSequence);
                }
                return;
            }
            bool editSeat=!Playing && !Drafting && p.leaderRuleCapable && m.type=="seat" && m.modeRevision==modeRevision;
            bool ready=!Playing && !Drafting && m.type=="ready" && (!p.hexCapable || m.modeRevision==modeRevision);
            bool draft=Drafting && !Playing && (m.type=="pick" || m.type=="confirm");
            bool order=Playing && m.type=="order" && m.order!=null && (AllowedOrders.Contains(m.order.type) || ValidHexOrder(m.order) ||
                CompanionInput26.ValidOrder(m.order) ||
                (m.order.type=="emote001" && m.order.id?.Length==1 && m.order.id[0]>='0' && m.order.id[0]<='5'));
            if(!ready && !editSeat && !draft && !order)return;
            if(p.numbered)
            {
                if(m.orderSequence<=lastOrders[p.id])return;
                lastOrders[p.id]=m.orderSequence;
            }
            if(editSeat)
            {
                var problem=EditRoomSeat(p.id,m.team,m.hero,m.summons);
                if(problem!=null)p.Send(new RoomMessage{type="error",error=problem});
                return;
            }
            if(draft && RoomLeaders.Excluded(NoLeaders,m.hero))
            {
                p.Send(new RoomMessage{type="error",error=RoomLeaders.Label});
                return;
            }
            if(ready){seats.Find(s=>s.id==p.id).ready=!m.notReady;Lobby();return;}
            m.player=p.id;Received?.Invoke(m);
        }

        void Welcome(Peer peer)
        {
            peer.Send(new RoomMessage {
                type="welcome",player=peer.id,map=Map,ticket=tickets[peer.id],fixedTeams=FixedTeams,hexMode=HexMode,noLeaders=NoLeaders,leaderRuleCapable=true,draftEnabled=choice.draft,modeRevision=modeRevision,
                roomProtocol=peer.numbered?NumberedProtocol:0,
                orderSequence=peer.numbered?lastOrders[peer.id]:0
            });
        }

        // A disconnected seat has no live audience. Its cached packet predates
        // the outage, and a finished match has no future tick to replace it.
        void PublishRestored(EmbeddedMatch match,Peer peer)
        {
            match.Reconnect(peer.id);
            var active=recipients;
            var target=active.First(a=>a.packed.Contains(peer) || a.legacy.Contains(peer));
            var team=target.team;
            string view=target.privateSeat==null?"public":match.UnityDelivery(team,peer.id);
            if(view=="public")
                view=active.Any(a=>a.team==team && a.legacy.Length!=0)?match.TeamView(team):match.UnityPublic(team);
            if(target.privateSeat!=null)PublishView(target,view);
            else if(peer.packedSnapshots)peer.SendFrame(RoomFrames.Pack(view),true);
            else peer.SendFrame(RoomFrames.Json(new RoomMessage{type="snapshot",view=view}),true);
        }

        void Recover(Peer peer,int sequence)
        {
            // Never use the team or player supplied by the request.
            var latest=(HexMode || !trainingDuel && peer.numbered)?PrivateView(peer.id):ViewFor(seats.Find(s=>s.id==peer.id).team);
            lock(latest)
                if(latest.packet!=null && latest.sequence>sequence)peer.SendFrame(latest.packet,true);
        }

        void SendAction(RoomMessage action)
        {
            if(Host || Reconnecting || PlayerId==null || peers.Count==0)return;
            action.orderSequence=peers[0].numbered?checked(++sentOrder):0;
            peers[0].Send(action);
        }
        static readonly HashSet<string> Summoners=new HashSet<string>{"flash","heal","ghost","ignite","exhaust","smite","barrier"};
        static readonly HashSet<string> AllowedOrders=new HashSet<string>{"move","moveTo","attack","northAim","wardAttackP0","skill","talulahExtra","summon","recall","heal","buy","sell","item160","learn","cost","buyHarvester","evolveLogos195","autoEquip171","customBuild171","beacon1512","amiyaShift1512","costAi159G","recallCancel"};
        void Lobby(){if(!Playing)Broadcast(new RoomMessage{type="lobby",seats=Seats,hexMode=HexMode,noLeaders=NoLeaders,leaderRuleCapable=true,draftEnabled=choice.draft,modeRevision=modeRevision});}
        // Reliable UI messages never enter the simulation's numbered command stream.
        static bool ValidMapPing(int kind,float x,float z)=>kind>=1 && kind<=3 &&
            float.IsFinite(x) && float.IsFinite(z);

        public void SendMapPing(int kind,float x,float z)
        {
            if(!Playing || trainingDuel || Reconnecting || PlayerId==null || !ValidMapPing(kind,x,z))return;
            RelayMapPing(PlayerId,kind,x,z);
        }

        void RelayMapPing(string sender,int kind,float x,float z)
        {
            var message=new RoomMessage{type="mapPing",player=sender,order=new BattleOrder{i=kind,x=x,z=z}};
            if(!Host)
            {
                if(peers.Count>0)peers[0].Send(message);
                return;
            }
            // Use the authenticated seat. The sender already drew its own ping.
            string team=seats.Find(s=>s.id==sender)?.team;
            if(team!="A" && team!="E")return;
            message.team=team;
            foreach(var peer in peers)
                if(peer.id!=null && peer.id!=sender && seats.Find(s=>s.id==peer.id)?.team==team)
                    peer.Send(message);
            if(sender!=PlayerId && seats.Find(s=>s.id==PlayerId)?.team==team)Received?.Invoke(message);
        }
        void Broadcast(RoomMessage m){foreach(var p in peers)if(!Host || p.id!=null)p.Send(m);}
        public void Ready()=>SetReady(true);
        public bool CanStart=>Host && !Playing && seats.TrueForAll(s=>s.ready && !RoomLeaders.Excluded(NoLeaders,s.hero));
        public void DraftState(string json){if(Host){Drafting=true;lastDraft=json;Broadcast(new RoomMessage{type="draft",view=json});}}
        public void DraftChoice(RoomMessage m){if(Drafting)SendAction(m);}
        public void StartMatch(string customGeometry=null){if(!CanStart)throw new InvalidOperationException("Waiting for players");Playing=true;customMap=customGeometry;Broadcast(new RoomMessage{type="start",map=Map,hexMode=HexMode,noLeaders=NoLeaders,leaderRuleCapable=true,draftEnabled=choice.draft,modeRevision=modeRevision,view=customGeometry});RefreshRecipients();}
        public void Order(BattleOrder order){if(Playing)SendAction(new RoomMessage{type="order",order=order});}
        public void Publish(EmbeddedMatch match)
        {
            // The cache lives for one Publish call only. Never share private
            // candidate rows, or retain a frame across an order or a tick.
            byte[] blue=null,red=null;
            string fullBlue=null,fullRed=null;
            var active=recipients;
            // Legacy JSON peers require the full team projection. Share its exact
            // public bytes with contemporary peers, never personal offers/timers.
            foreach(var target in active)
            {
                if(target.legacy.Length==0)continue;
                if(target.team=="A")fullBlue??=match.TeamView("A");
                else if(target.team=="E")fullRed??=match.TeamView("E");
            }
            foreach(var target in active)
            {
                if(target.privateSeat==null)
                {
                    PublishView(target,(target.team=="A"?fullBlue:fullRed)??match.UnityTeamView(target.team));
                    continue;
                }
                string view=match.UnityDelivery(target.team,target.privateSeat);
                if(view!="public"){PublishView(target,view);continue;}
                if(target.team=="A")PublishPublic(match,target,ref blue,fullBlue);
                else if(target.team=="E")PublishPublic(match,target,ref red,fullRed);
                else throw new InvalidDataException("Unknown hex team");
            }
        }

        static void PublishPublic(EmbeddedMatch match,Audience target,ref byte[] frame,string fullTeam)
        {
            var latest=target.privateView;
            // Always enter the VM before locking the recovery cache.
            var first=frame==null?(fullTeam??match.UnityPublic(target.team)):null;
            lock(latest)
            {
                int sequence=checked(++latest.sequence);
                if(frame==null)frame=RoomFrames.Pack(first,sequence);
                latest.packet=RoomFrames.SequenceFor(frame,sequence);
                foreach(var peer in target.packed)peer.SendFrame(latest.packet,true);
            }
        }

        void PublishView(Audience target,string view)
        {
            if(target.packed.Length>0)
            {
                var latest=target.privateView??ViewFor(target.team);
                lock(latest)
                {
                    int sequence=target.numbered?checked(++latest.sequence):0;
                    var packet=RoomFrames.Pack(view,sequence);
                    latest.packet=target.numbered?packet:null;
                    byte[] legacy=null;
                    foreach(var peer in target.packed)
                    {
                        if(!peer.numbered && legacy==null)legacy=RoomFrames.LegacyFrame(packet);
                        peer.SendFrame(peer.numbered?packet:legacy,true);
                    }
                }
            }
            if(target.legacy.Length>0)
            {
                var packet=RoomFrames.Json(new RoomMessage{type="snapshot",view=view});
                foreach(var peer in target.legacy)peer.SendFrame(packet,true);
            }
        }

        public void Dispose()
        {
            recipients=Array.Empty<Audience>();
            if(!trainingDuel)choice.hexMode=false;
            listener?.Stop();joining?.Close();
            foreach(var peer in peers)peer.Dispose();
            peers.Clear();
        }
    }
}
