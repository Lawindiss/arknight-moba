using System;
using System.Linq;
using System.Threading;
using AshLan;
using UnityEngine;

public static partial class UnityRoomSmoke
{
    public static void Verify()
    {
        VerifyStream();
        var a=new MatchOptions {hero="ulpian",team="A"};
        var e=new MatchOptions {hero="chen",team="E"};
        using(var core=new EmbeddedMatch())
        using(var host=new NativeRoom(a,core.Catalog,true,"",loopbackOnly:true,loopbackPort:0))
        using(var guest=new NativeRoom(e,core.Catalog,false,"127.0.0.1",loopbackOnly:true,loopbackPort:host.RoomPort))
        {
            Snapshot snapshot=null;
            bool accepted=false,packed=false;
            host.Received=m=>{if(m.type=="order")accepted=core.RemoteOrder(m.player,m.order);};
            bool restored=false,lost=false;
            host.RestoredSeat=id=>{core.Reconnect(id);restored=true;};
            host.LostSeat=id=>{core.Disconnect(id);lost=true;};
            guest.Received=m=>{if(m.type=="snapshot")
            {
                packed=m.packedSnapshots;
                snapshot=JsonUtility.FromJson<Snapshot>(m.view);
            }};
            Action pump=()=>{host.Pump();guest.Pump();Thread.Sleep(1);};
            Wait(()=>guest.PlayerId!=null,pump);
            guest.Ready();
            Wait(()=>host.Seats.Length==2 && host.CanStart,pump);
            a.seats=host.Seats;
            core.Begin(a);
            host.StartMatch(); host.Publish(core);
            Wait(()=>snapshot!=null && guest.Playing,pump);
            if(!packed)throw new Exception("Guest did not negotiate packed frames");
            var first=snapshot.units.First(u=>u.id==guest.PlayerId);
            if(snapshot.units.Any(u=>u.id=="local"))throw new Exception("Opposing spawn visible");
            guest.Order(new BattleOrder {type="moveTo",x=0,z=0});
            Wait(()=>accepted,pump);
            core.Step(80);host.Publish(core);
            Wait(()=>snapshot.time>=3.99f,pump);
            var moved=snapshot.units.First(u=>u.id==guest.PlayerId);
            if(Math.Abs(first.x-moved.x)<2)throw new Exception("Guest failed to move");
            // Break the established socket while keeping the client session alive.
            var members=typeof(NativeRoom).GetField("peers",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var peer=((System.Collections.IList)members.GetValue(guest))[0];
            ((System.Net.Sockets.TcpClient)peer.GetType().GetField("socket").GetValue(peer)).Close();
            string seat=guest.PlayerId;
            Wait(()=>lost && restored && !guest.Reconnecting,pump);
            packed=false;snapshot=null;
            core.Step(1);host.Publish(core);
            Wait(()=>snapshot!=null && snapshot.time>=4.04f,pump);
            if(!packed || snapshot.units.All(u=>u.id!=seat))throw new Exception("Missing view on reconnect");
            accepted=false;guest.Order(new BattleOrder{type="moveTo",x=3,z=3});
            Wait(()=>accepted,pump);
            if(guest.PlayerId!=seat || host.Seats.Length!=2)throw new Exception("Rejoin changed roster");
            Debug.Log("NATIVE_ROOM_PASS guest movement, team vision and same-seat reconnect via TCP");
        }
    }
    // Nine live TCP clients plus the host. Throttle reads for one guest
    // for thirty ticks and verify that the other team keeps getting fresh views.
    public static void VerifyFiveVsFive()
    {
        const string map="sanctuary-forest-185";
        var heroes=new[]{"ulpian","chen","eyja","exusiai","saria","nearl2","texas2","logos","typhon","haruka"};
        var a=new MatchOptions {map=map,hero=heroes[0],team="A"};
        using var core=new EmbeddedMatch(true);
        using var host=new NativeRoom(a,core.Catalog,true,"",loopbackOnly:true,loopbackPort:0);
        var clients=new NativeRoom[9];
        var views=new Snapshot[9];
        var accepted=new System.Collections.Generic.HashSet<string>();
        var pings=new int[10];
        void CheckPing(RoomMessage m,int index)
        {
            if(m.type!="mapPing")return;
            string expected=index<4 || index==9?"A":"E";
            Require(m.team==expected && (expected=="E"?m.order.i==3:m.order.i==1 || m.order.i==2),
                "Map ping crossed teams");
            Require(m.order.x==17 && m.order.z==-25 && m.player!=(index==9?host:clients[index]).PlayerId,
                "Wrong map location or duplicate echo");
            Require((pings[index] & (1<<m.order.i))==0,"Duplicate map ping");
            pings[index]|=1<<m.order.i;
        }
        host.Received=m=>{
            CheckPing(m,9);
            if(m.type=="order" && core.RemoteOrder(m.player,m.order))accepted.Add(m.player);
        };
        bool pause=false;
        void Pump()
        {
            host.Pump();
            for(int i=pause?1:0;i<clients.Length;i++)clients[i].Pump();
            Thread.Sleep(1);
        }
        try
        {
            for(int i=0;i<clients.Length;i++)
            {
                int index=i;
                var options=new MatchOptions{map=map,hero=heroes[i+1],team=i<4?"A":"E"};
                var c=clients[i]=new NativeRoom(options,core.Catalog,false,"127.0.0.1",loopbackOnly:true,loopbackPort:host.RoomPort);
                c.Received=m=>{
                    CheckPing(m,index);
                    if(m.type=="error")throw new Exception(m.error);
                    if(m.type=="snapshot")views[index]=JsonUtility.FromJson<Snapshot>(m.view);
                };
            }
            Wait(()=>clients.All(c=>c.PlayerId!=null),Pump);
            foreach(var c in clients)c.Ready();
            Wait(()=>host.Seats.Length==10 && host.CanStart,Pump);
            a.seats=host.Seats;
            core.Begin(a);
            host.StartMatch();
            host.Publish(core);
            Wait(()=>views.All(v=>v!=null),Pump);
            clients[0].SendMapPing(1,17,-25);
            host.SendMapPing(2,17,-25);
            clients[4].SendMapPing(3,17,-25);
            Wait(()=>pings.SequenceEqual(new[]{4,6,6,6,0,8,8,8,8,2}),Pump);
            Debug.Log("TEAM_PING_PASS 5v5 host, guests, team isolation and no echo");
            for(int i=0;i<clients.Length;i++)
            {
                var view=views[i];
                if(view.roster.Length!=10 || view.units.All(u=>u.id!=clients[i].PlayerId)
                    || view.units.Any(u=>u.kind=="hero" && u.team!=(i<4?"A":"E")))
                    throw new Exception("Wrong visibility on seat "+i);
                clients[i].Order(new BattleOrder{type="learn",i=0});
            }
            Wait(()=>accepted.Count==9,Pump);
            pause=true;
            for(int i=0;i<30;i++){core.Step(1);host.Publish(core);Pump();}
            Wait(()=>views.Skip(1).All(v=>v.time>=1.49f),Pump);
            if(views[0].time>0)throw new Exception("Expected paused reader");
            pause=false;
            Wait(()=>views.All(v=>v.time>=1.49f),Pump);
            for(int i=0;i<clients.Length;i++)
                if(clients[i].Reconnecting || views[i].units.First(u=>u.id==clients[i].PlayerId).skillLv[0]!=1)
                    throw new Exception("Lost skill or timed out "+i);
            Debug.Log("NATIVE_5V5_PASS nine peers, both teams, ability orders and a paused reader");
        }
        finally { foreach(var c in clients)c?.Dispose(); }
    }

    static void VerifyStream()
    {
        var packets=new System.Collections.Generic.List<string>();
        using var stream=new RoomStream(packets.Add);
        var receive=typeof(RoomStream).GetMethod("ReceiveData",
            System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        bool Feed(byte[] bytes)=>(bool)receive.Invoke(stream,new object[]{bytes,bytes.Length});
        var utf8=System.Text.Encoding.UTF8;
        var prefix=utf8.GetBytes("retry: 1500\n\n: ping\ndata: {\"room\":\"陈");
        int at=prefix.Length-2; // inside a three-byte character
        if(!Feed(prefix.Take(at).ToArray()) ||
           !Feed(prefix.Skip(at).Concat(utf8.GetBytes("\"}\r\n\ndata:{\"time\":2}\n\n")).ToArray()) ||
           !packets.SequenceEqual(new[]{"{\"room\":\"陈\"}","{\"time\":2}"}))
            throw new Exception("Room SSE framing failed");
        var large="data: "+new string('x',72000);
        if(!Feed(utf8.GetBytes(large)) || !Feed(new byte[]{10}) || packets.Last().Length!=72000)
            throw new Exception("Split SSE line failed");
        if(Feed(new byte[4*1024*1024+1]))throw new Exception("Oversized SSE line accepted");
    }

    static void Wait(Func<bool> condition,Action pump)
    {
        var until=DateTime.UtcNow.AddSeconds(10);
        while(!condition()){if(DateTime.UtcNow>until)throw new TimeoutException();pump();}
    }
}
