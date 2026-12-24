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
        public bool unlocked,packedSnapshots,fixedTeams;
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
        sealed class Peer : IDisposable
        {
            public readonly TcpClient socket;
            readonly NativeRoom owner;
            readonly Queue<byte[]> reliable=new Queue<byte[]>();
            readonly byte[] header=new byte[4];
            byte[] body,latest;
            int offset;
            public string id;
            public float lastSeen,windowStart;
            public int frameCount;
            readonly NetworkStream stream;
            readonly object gate=new object();
            bool writing,closed;
            volatile Exception writeError;
            public bool packedSnapshots,numbered;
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

            public void Pump(NativeRoom room)
            {
                if(writeError!=null)throw new IOException("Peer write failed",writeError);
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
                            if(numbered && sequence<=room.receivedSnapshot)continue;
                            if(newest==null || sequence>=RoomFrames.Sequence(newest))newest=wire;
                            continue;
                        }
                        if(newest!=null){room.Handle(this,RoomFrames.Read(newest,true));newest=null;}
                        room.Handle(this,RoomFrames.Read(wire,!host));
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
            public string team;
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
            recipients=peers.Where(p=>p.id!=null)
                .GroupBy(p=>seats.Find(s=>s.id==p.id).team)
                .Select(g=>new Audience {
                    team=g.Key,packed=g.Where(p=>p.packedSnapshots).ToArray(),
                    legacy=g.Where(p=>!p.packedSnapshots).ToArray(),
                    numbered=g.Any(p=>p.numbered)
                }).ToArray();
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
                    Map=choice.map;PlayerId="local";
                    FixedTeams=choice.scrim?.Length==10 && !choice.draft && !trainingDuel;
                    listener=new TcpListener(loopbackOnly?IPAddress.Loopback:IPAddress.Any,RoomPort);
                    listener.Start(10);
                    RoomPort=((IPEndPoint)listener.LocalEndpoint).Port;
                    seats.Add(new Seat {id=PlayerId,name=LanClient.RoomAlias(alias,"Host"),team=choice.team,hero=choice.hero,summons=choice.summons,ready=true,theresisTrialUnlocked=choice.unlocked});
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
                        map=trainingDuel?TrainingProtocol:null,
                        packedSnapshots=true,roomProtocol=NumberedProtocol,ticket=ticket,hero=choice.hero,team=choice.team,summons=choice.summons,unlocked=choice.unlocked});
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
                        else{seats.RemoveAll(s=>s.id==peer.id);tickets.Remove(peer.id);lastOrders.Remove(peer.id);}
                        Lobby();
                    }
                }
            }
        }

        void Handle(Peer p,RoomMessage m)
        {
            if(m.type=="ping")return;
            if(!Host)
            {
                if(m.type=="welcome")
                {
                    PlayerId=m.player;Map=m.map;FixedTeams=m.fixedTeams;ticket=m.ticket;retryDeadline=0;
                    p.numbered=m.roomProtocol>=NumberedProtocol;
                    if(p.numbered)sentOrder=Math.Max(sentOrder,m.orderSequence);
                }
                if(m.type=="lobby" && m.seats!=null){seats.Clear();seats.AddRange(m.seats);}
                if(m.type=="start")
                {
                    Map=m.map;Playing=true;
                    // The renderer starts from an empty view on (re)join.
                    receivedSnapshot=0;lastSnapshotAt=Time.realtimeSinceStartup;
                }
                if(m.type=="snapshot")
                {
                    if(!Playing || (p.numbered && m.snapshotSequence<=receivedSnapshot))return;
                    receivedSnapshot=m.snapshotSequence;lastSnapshotAt=Time.realtimeSinceStartup;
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
                if(m.type=="resume" && !string.IsNullOrEmpty(m.ticket))
                {
                    var id=tickets.FirstOrDefault(entry=>entry.Value==m.ticket && !peers.Any(peer=>peer.id==entry.Key)).Key;
                    if(id==null || lastOrders.ContainsKey(id)!=p.numbered)throw new InvalidDataException();
                    p.id=id;
                    Welcome(p);
                    if(Playing)
                    {
                        p.Send(new RoomMessage{type="start",map=Map,view=customMap});
                        RefreshRecipients();
                        RestoredSeat?.Invoke(p.id);
                        if(p.numbered)Recover(p,0);
                    }
                    else if(Drafting)p.Send(new RoomMessage{type="draft",view=lastDraft});
                    Lobby();return;
                }
                if(m.type!="join" || Playing || Drafting)throw new InvalidDataException();
                int capacity=Math.Max(1,catalog.maps.First(m=>m.id==Map).teamSize);
                if(FixedTeams && (!Scrim.HasSeat(m.team,m.hero) || seats.Any(s=>s.hero==m.hero)))
                {
                    p.Send(new RoomMessage{type="error",error="5v5 席位不符或已被占用，请离房后选择空闲位置。"});
                    return;
                }
                if((m.team!="A"&&m.team!="E") || (m.hero=="theresis"?!m.unlocked:!catalog.heroes.Any(h=>h.id==m.hero)) ||
                    seats.Count(s=>s.team==m.team)>=capacity || seats.Any(s=>s.team==m.team&&s.hero==m.hero) ||
                    m.summons==null || m.summons.Length!=2 || m.summons.Distinct().Count()!=2 ||
                    m.summons.Any(s=>!Summoners.Contains(s))) {p.Send(new RoomMessage{type="error",error="Unavailable hero, team or loadout"});return;}
                p.id="guest"+(++nextSeat);
                // Guests on the previous protocol omit name. Always validate it
                // here before displaying or forwarding the roster to other peers.
                seats.Add(new Seat {id=p.id,hero=m.hero,team=m.team,name=LanClient.RoomAlias(m.name,p.id),summons=m.summons,theresisTrialUnlocked=m.unlocked});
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
            bool ready=!Playing && m.type=="ready";
            bool draft=Drafting && !Playing && (m.type=="pick" || m.type=="confirm");
            bool order=Playing && m.type=="order" && m.order!=null && AllowedOrders.Contains(m.order.type);
            if(!ready && !draft && !order)return;
            if(p.numbered)
            {
                if(m.orderSequence<=lastOrders[p.id])return;
                lastOrders[p.id]=m.orderSequence;
            }
            if(ready){seats.Find(s=>s.id==p.id).ready=true;Lobby();return;}
            m.player=p.id;Received?.Invoke(m);
        }

        void Welcome(Peer peer)
        {
            peer.Send(new RoomMessage {
                type="welcome",player=peer.id,map=Map,ticket=tickets[peer.id],fixedTeams=FixedTeams,
                roomProtocol=peer.numbered?NumberedProtocol:0,
                orderSequence=peer.numbered?lastOrders[peer.id]:0
            });
        }

        void Recover(Peer peer,int sequence)
        {
            // Never use the team or player supplied by the request.
            var latest=ViewFor(seats.Find(s=>s.id==peer.id).team);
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
        static readonly HashSet<string> AllowedOrders=new HashSet<string>{"move","moveTo","attack","skill","summon","recall","heal","buy","sell","item160","learn","cost","buyHarvester","evolveLogos195","autoEquip171","customBuild171","beacon1512","amiyaShift1512","costAi159G","recallCancel"};
        void Lobby(){if(!Playing)Broadcast(new RoomMessage{type="lobby",seats=Seats});}
        void Broadcast(RoomMessage m){foreach(var p in peers)if(!Host || p.id!=null)p.Send(m);}
        public void Ready()=>SendAction(new RoomMessage{type="ready"});
        public bool CanStart=>Host && !Playing && seats.TrueForAll(s=>s.ready);
        public void DraftState(string json){if(Host){Drafting=true;lastDraft=json;Broadcast(new RoomMessage{type="draft",view=json});}}
        public void DraftChoice(RoomMessage m){if(Drafting)SendAction(m);}
        public void StartMatch(string customGeometry=null){if(!CanStart)throw new InvalidOperationException("Waiting for players");Playing=true;customMap=customGeometry;Broadcast(new RoomMessage{type="start",map=Map,view=customGeometry});RefreshRecipients();}
        public void Order(BattleOrder order){if(Playing)SendAction(new RoomMessage{type="order",order=order});}
        public void Publish(EmbeddedMatch match)
        {
            foreach(var target in recipients)
            {
                // A mixed team still pays for only one visibility calculation.
                var view=target.legacy.Length==0?match.UnityTeamView(target.team):match.TeamView(target.team);
                PublishView(target,view);
            }
        }

        void PublishView(Audience target,string view)
        {
            if(target.packed.Length>0)
            {
                var latest=ViewFor(target.team);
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
            listener?.Stop();joining?.Close();
            foreach(var peer in peers)peer.Dispose();
            peers.Clear();
        }
    }
}
