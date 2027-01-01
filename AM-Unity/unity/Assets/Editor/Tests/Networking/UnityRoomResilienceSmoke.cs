using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using AshLan;
using UnityEngine;

public static partial class UnityRoomSmoke
{
    static void Require(bool value,string detail)
    {
        if(!value)throw new InvalidOperationException("Room resilience: "+detail);
    }

    // Exercise the actual TCP transport. Faults are applied to complete
    // application frames at the receiving socket, not to IP packets.
    public static void VerifyResilience()
    {
        using var core=new EmbeddedMatch();
        VerifyLobbyCycles(core.Catalog);
        VerifyRecovery(core);
        VerifyLoadingBacklog(core);
        VerifyLegacy(core);
        Debug.Log("NATIVE_RESILIENCE_PASS 10 lobby cycles, duplicate commands, delayed and omitted full frames, team views, reconnect, legacy JSON and DEFLATE");
    }

    static void VerifyLobbyCycles(MatchCatalog catalog)
    {
        using var host=new NativeRoom(new MatchOptions(),catalog,true,"",loopbackOnly:true,loopbackPort:0);
        var ids=new HashSet<string>();
        for(int i=0;i<10;i++)
        {
            using(var guest=new NativeRoom(new MatchOptions{team="E"},catalog,false,"127.0.0.1",loopbackOnly:true,loopbackPort:host.RoomPort))
            {
                void Pump(){host.Pump();guest.Pump();Thread.Sleep(1);}
                Wait(()=>guest.PlayerId!=null,Pump);
                Require(ids.Add(guest.PlayerId),"reused a departed lobby seat");
                guest.Ready();
                Wait(()=>host.Seats.Length==2 && host.CanStart,Pump);
            }
            Wait(()=>host.Seats.Length==1,()=>{host.Pump();Thread.Sleep(1);});
            Require(host.CanStart,"departed lobby seat blocked a new match");
        }
    }

    static object OnlyPeer(NativeRoom room)
    {
        var field=typeof(NativeRoom).GetField("peers",BindingFlags.Instance|BindingFlags.NonPublic);
        return ((IList)field.GetValue(room))[0];
    }

    static TcpClient SocketOf(NativeRoom room)
    {
        var peer=OnlyPeer(room);
        return (TcpClient)peer.GetType().GetField("socket").GetValue(peer);
    }

    static void Inject(NativeRoom room,RoomMessage message)
    {
        var peer=OnlyPeer(room);
        peer.GetType().GetMethod("Send").Invoke(peer,new object[]{message});
    }

    static byte[] ReadFrame(TcpClient client)
    {
        client.ReceiveTimeout=3000;
        var stream=client.GetStream();
        void Read(byte[] data,int start)
        {
            while(start<data.Length)
            {
                int n=stream.Read(data,start,data.Length-start);
                if(n==0)throw new EndOfStreamException("Room smoke socket closed");
                start+=n;
            }
        }
        var header=new byte[4];
        Read(header,0);
        int length=(header[0]<<24)|(header[1]<<16)|(header[2]<<8)|header[3];
        Require(length>=2 && length<=4*1024*1024,"invalid application frame length");
        var frame=new byte[4+length];
        Buffer.BlockCopy(header,0,frame,0,4);
        Read(frame,4);
        return frame;
    }

    static byte[] DropSnapshot(NativeRoom guest)
    {
        var client=SocketOf(guest);
        for(int i=0;i<12;i++)
        {
            var frame=ReadFrame(client);
            if(frame[4]==2)return frame;
            var control=JsonUtility.FromJson<RoomMessage>(Encoding.UTF8.GetString(frame,4,frame.Length-4));
            Require(control.type=="ping","unexpected control while delaying a frame");
        }
        throw new TimeoutException("No numbered snapshot to delay");
    }

    static void VerifyRecovery(EmbeddedMatch core)
    {
        var options=new MatchOptions{hero="chen",team="A"};
        using var host=new NativeRoom(options,core.Catalog,true,"",loopbackOnly:true,loopbackPort:0);
        using var guest=new NativeRoom(new MatchOptions{hero="chen",team="E"},core.Catalog,false,"127.0.0.1",loopbackOnly:true,loopbackPort:host.RoomPort);
        var commands=new List<RoomMessage>();
        Snapshot view=null;
        int frames=0,rejected=0,protocol=0,confirmed=0;
        bool barrier=false,lost=false,restored=false;
        host.Received=m=>{
            if(m.type!="order")return;
            commands.Add(m);
            if(!core.RemoteOrder(m.player,m.order))rejected++;
        };
        host.LostSeat=id=>{core.Disconnect(id);lost=true;};
        host.RestoredSeat=id=>{core.Reconnect(id);restored=true;};
        guest.Received=m=>{
            if(m.type=="welcome"){protocol=m.roomProtocol;confirmed=m.orderSequence;}
            if(m.type=="snapshot"){view=core.GuestSnapshot(m.view);frames++;}
            if(m.type=="barrier")barrier=true;
        };
        void Pump(){host.Pump();guest.Pump();Thread.Sleep(1);}
        Wait(()=>guest.PlayerId!=null,Pump);
        string seat=guest.PlayerId;
        Require(protocol==1,"protocol negotiation");
        guest.Ready();
        Wait(()=>host.Seats.Length==2 && host.CanStart,Pump);
        options.seats=host.Seats;
        core.Begin(options);
        host.StartMatch();
        host.Publish(core);
        Wait(()=>view!=null,Pump);
        Require(view.units.Any(u=>u.id==seat) && view.units.All(u=>u.id!="local"),"spawn visibility");
        guest.Order(new BattleOrder{type="learn",i=0});
        Wait(()=>commands.Count>0,Pump);
        var learn=commands[0];
        Require(learn.orderSequence>0,"missing input number");
        Inject(guest,learn);
        Inject(guest,new RoomMessage{type="order",order=learn.order});
        guest.Order(new BattleOrder{type="moveTo",x=0,z=0});
        Wait(()=>commands.Count>=2,Pump);
        Require(commands.Count==2 && commands[1].order.type=="moveTo" && rejected==0,"duplicate or unnumbered order replayed");
        Require(core.Order("{\"type\":\"moveTo\",\"x\":0,\"z\":0}"),"host movement");
        core.Step(90);
        host.Publish(core);
        var delayed=DropSnapshot(guest);
        core.Step(150);
        host.Publish(core);
        Wait(()=>view.time>=11.99f,Pump);
        var target=view.units.First(u=>u.id=="local");
        guest.Order(new BattleOrder{type="attack",target=target.id,p=new Point{x=target.x,z=target.z}});
        Wait(()=>commands.Count>=3,Pump);
        Require(commands.Count==3 && rejected==0,"guest attack");
        core.Step(8);
        host.Publish(core);
        var omitted=DropSnapshot(guest);
        var expected=JsonUtility.FromJson<Snapshot>(core.TeamView("E"));
        Require(expected.units.First(u=>u.id=="local").hp<target.hp,"attack did not damage the target");
        // No more steps or publishes. An idle heartbeat must repair a missed
        // last frame, which also matters when the host has a winner.
        Wait(()=>view.time>=expected.time-.001f,Pump);
        Require(view.units.First(u=>u.id=="local").hp==expected.units.First(u=>u.id=="local").hp,"HP after recovery");
        Require(view.units.Select(u=>u.id).SequenceEqual(expected.units.Select(u=>u.id)),"team units after recovery");
        Require(view.vision.Length==expected.vision.Length && view.vision.Zip(expected.vision,
            (a,b)=>a.x==b.x && a.z==b.z && a.r==b.r).All(same=>same),"team vision after recovery");
        var hit=view.events.Single(e=>e.type=="hit" && e.from==seat && e.to=="local" && e.n>0);
        Require(view.events.Select(e=>e.id).SequenceEqual(expected.events.Select(e=>e.id)),"combat event identity");
        int delivered=frames;
        var sender=OnlyPeer(host);
        foreach(var frame in new[]{omitted,delayed})
            sender.GetType().GetMethod("SendFrame").Invoke(sender,new object[]{frame,false});
        Inject(host,new RoomMessage{type="barrier"});
        Wait(()=>barrier,Pump);
        Require(frames==delivered && view.time==expected.time,"late frame rewound the client");

        long sent=host.SentBytes,received=host.ReceivedBytes;
        SocketOf(guest).Close();
        Wait(()=>lost && restored && !guest.Reconnecting && frames>delivered,Pump);
        Require(guest.PlayerId==seat && host.Seats.Length==2,"resume changed the seat");
        Require(confirmed==commands[2].orderSequence,"missing resume watermark");
        Inject(guest,commands[2]);
        Inject(guest,learn);
        guest.Order(new BattleOrder{type="moveTo",x=3,z=3});
        Wait(()=>commands.Count>=4,Pump);
        Require(commands.Count==4 && commands[3].order.type=="moveTo" && commands[3].orderSequence>confirmed &&
            rejected==0,"replayed or lost input after reconnect");
        Require(sent>0 && received>0 && host.SentBytes>sent && host.ReceivedBytes>received,"socket counters reset");
        Debug.Log($"NATIVE_RECOVERY_PASS seat={seat} delivered={frames} hit={hit.id}/{hit.n} commands={commands.Count} tx={host.SentBytes} rx={host.ReceivedBytes}");
    }

    // On a cold mobile start, loading an arena can take longer than five
    // seconds. Replay the queued TCP updates together without sleeping for
    // the duration of a slow load or depending on OS send buffer sizes.
    static void VerifyLoadingBacklog(EmbeddedMatch core)
    {
        const int count=124;
        var options=new MatchOptions{team="A",hero="chen"};
        using var host=new NativeRoom(options,core.Catalog,true,"",loopbackOnly:true,loopbackPort:0);
        using var guest=new NativeRoom(new MatchOptions{team="E",hero="ulpian"},core.Catalog,false,
            "127.0.0.1",loopbackOnly:true,loopbackPort:host.RoomPort);
        int latest=0;
        bool lost=false;
        host.LostSeat=_=>lost=true;
        guest.Received=m=>{if(m.type=="snapshot")latest=m.snapshotSequence;};
        void Pump()
        {
            host.Pump();guest.Pump();
            Require(!lost && !guest.Reconnecting,"guest disconnected while catching up");
            Thread.Sleep(1);
        }
        Wait(()=>guest.PlayerId!=null,Pump);
        guest.Ready();
        Wait(()=>host.Seats.Length==2 && host.CanStart,Pump);
        options.seats=host.Seats;
        core.Begin(options);host.StartMatch();host.Publish(core);
        Wait(()=>latest>0,Pump);
        int first=latest;
        var receiver=SocketOf(guest);
        using var backlog=new MemoryStream();
        for(int i=0;i<count;i++)
        {
            host.Publish(core);
            var frame=ReadFrame(receiver);
            backlog.Write(frame,0,frame.Length);
        }
        var replay=SocketOf(host).GetStream().WriteAsync(backlog.GetBuffer(),0,(int)backlog.Length);
        Wait(()=>replay.IsCompleted && latest>=first+count,Pump);
        replay.GetAwaiter().GetResult();
        host.Publish(core);
        Wait(()=>latest>first+count,Pump);
        Debug.Log($"ROOM_LOADING_BACKLOG_PASS queued={count} latest={latest}");
    }

    static void SendLegacy(TcpClient client,string json)
    {
        byte[] bytes=Encoding.UTF8.GetBytes(json);
        int count=bytes.Length;
        var stream=client.GetStream();
        stream.Write(new byte[]{(byte)(count>>24),(byte)(count>>16),(byte)(count>>8),(byte)count},0,4);
        stream.Write(bytes,0,count);
    }

    static string LegacySnapshot(TcpClient client,bool packed)
    {
        for(int i=0;i<32;i++)
        {
            var frame=ReadFrame(client);
            if(frame[4]==1)
            {
                Require(packed,"plain peer received compressed data");
                using var stream=new MemoryStream(frame,9,frame.Length-9,false);
                using var inflater=new DeflateStream(stream,CompressionMode.Decompress);
                using var text=new StreamReader(inflater,Encoding.UTF8);
                return text.ReadToEnd();
            }
            Require(frame[4]!=2,"numbered frame sent without negotiation");
            var message=JsonUtility.FromJson<RoomMessage>(Encoding.UTF8.GetString(frame,4,frame.Length-4));
            if(message.type=="snapshot"){Require(!packed,"packed peer received plain data");return message.view;}
        }
        throw new TimeoutException("Legacy peer received no snapshot");
    }

    static void VerifyLegacy(EmbeddedMatch core)
    {
        const string map="sanctuary-forest-185";
        var options=new MatchOptions{map=map,hero="chen",team="A"};
        using var host=new NativeRoom(options,core.Catalog,true,"",loopbackOnly:true,loopbackPort:0);
        using var current=new NativeRoom(new MatchOptions{map=map,hero="chen",team="E"},core.Catalog,false,"127.0.0.1",loopbackOnly:true,loopbackPort:host.RoomPort);
        using var plain=new TcpClient("127.0.0.1",host.RoomPort);
        using var packed=new TcpClient("127.0.0.1",host.RoomPort);
        string modern=null;
        int accepted=0;
        host.Received=m=>{if(m.type=="order" && core.RemoteOrder(m.player,m.order))accepted++;};
        current.Received=m=>{if(m.type=="snapshot")modern=m.view;};
        void Pump(){host.Pump();current.Pump();Thread.Sleep(1);}
        SendLegacy(plain,"{\"type\":\"join\",\"team\":\"E\",\"hero\":\"saria\",\"summons\":[\"flash\",\"heal\"]}");
        SendLegacy(packed,"{\"type\":\"join\",\"team\":\"E\",\"hero\":\"eyja\",\"summons\":[\"flash\",\"heal\"],\"packedSnapshots\":true}");
        Wait(()=>host.Seats.Length==4 && current.PlayerId!=null,Pump);
        current.Ready();
        foreach(var peer in new[]{plain,packed})SendLegacy(peer,"{\"type\":\"ready\"}");
        Wait(()=>host.CanStart,Pump);
        options.seats=host.Seats;
        core.Begin(options);
        host.StartMatch();
        host.Publish(core);
        Wait(()=>modern!=null,Pump);
        Require(modern==LegacySnapshot(plain,false) && modern==LegacySnapshot(packed,true),"mixed team payloads diverged");
        Require(JsonUtility.FromJson<Snapshot>(modern).units.All(u=>u.id!="local"),"mixed team visibility");
        foreach(var peer in new[]{plain,packed})SendLegacy(peer,"{\"type\":\"order\",\"order\":{\"type\":\"learn\",\"i\":0}}");
        Wait(()=>accepted==2,Pump);
    }
}
