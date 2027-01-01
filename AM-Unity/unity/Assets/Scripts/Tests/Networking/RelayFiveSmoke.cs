#if UNITY_EDITOR
using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

namespace AshLan
{
    public static class RelayFiveSmoke
    {
        // Use the same relay listener, WebSocket challenges and stream pumps
        // without running a forwarding client or using the account.
        public static void Verify()
        {
            CheckMonitor();
            Loopback(false);
            Loopback(true);
        }

        static void CheckMonitor()
        {
            byte[] Body(byte[] packet)=>packet[4..];
            var host=new PeerMonitor(0,0);
            var guest=new PeerMonitor(0,0);
            var first=guest.Reply(Body(host.Request(0)),.02f,1);
            host.Accept(Body(first),.08f);
            Check(host.Rtt==80 && host.Jitter==-1 && host.Gap==-1,"initial telemetry");
            guest.StartMatch(.1f,6);
            guest.Presented(.6f);
            guest.Presented(.65f);
            var second=guest.Reply(Body(host.Request(1)),1.1f,66);
            host.Accept(Body(first),1.15f);
            Check(host.Rtt==80,"old probe");
            host.Accept(Body(second),1.2f);
            Check(host.Rtt==200 && host.Jitter==120 && host.Gap==450 && host.Fps==60,"stall and jitter");
            Check(host.Request(1.5f)==null && host.Stale(5.3f),"cadence and timeout");
            Debug.Log("ROOM_MONITOR_PASS RTT, jitter, FPS, stall, duplicate and timeout");
        }

        static void Loopback(bool fixedTeams)
        {
            var probe=new TcpListener(IPAddress.Loopback,0);
            probe.Start();
            NativeRoom.TestRelayPort=((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            try { Run(false,fixedTeams); }
            finally { NativeRoom.TestRelayPort=0; }
        }

        // Explicit opt-in only. Requires an idle private SakuraFrp tunnel.
        public static void VerifyDomestic()
        {
            if(!RoomTunnel.CanHostDomestic)throw new Exception("No domestic host configured");
            Run(true,true);
        }

        static void Check(bool ok,string detail)
        {
            if(!ok)throw new Exception("5v5 relay: "+detail);
        }

        static void Run(bool live,bool fixedTeams)
        {
            using var core=new EmbeddedMatch();
            var options=new MatchOptions{grandSanctuary=true};
            Scrim.Pick(options,0);
            if(!fixedTeams)options.scrim=null;
            string code=NativeRoom.NewInternetCode(true);
            using var host=new NativeRoom(options,core.Catalog,true,"",internetCode:code);
            var clients=new NativeRoom[9];
            var views=new Snapshot[9];
            var started=new bool[9];
            var orders=new System.Collections.Generic.HashSet<string>();
            string rejected=null,geometry=null;
            bool restored=false,lost=false;
            host.Received=m=>{
                if(m.type=="order" && core.RemoteOrder(m.player,m.order,m.orderSequence))orders.Add(m.player);
            };
            host.LostSeat=id=>{core.Disconnect(id);lost=true;};
            host.RestoredSeat=id=>{core.Reconnect(id);restored=true;};
            void Pump()
            {
                host.Pump();
                foreach(var c in clients)c?.Pump();
                Thread.Sleep(2);
            }
            void Wait(string phase,Func<bool> condition,NativeRoom extra=null)
            {
                var deadline=DateTime.UtcNow.AddSeconds(25);
                while(!condition())
                {
                    Check(DateTime.UtcNow<deadline,phase+" timeout, seats="+host.Seats.Length);
                    Pump();
                    extra?.Pump();
                    Check(rejected==null,"join error "+rejected);
                }
            }
            try
            {
                Wait("tunnel",()=>host.TunnelReady);
                for(int i=0;i<clients.Length;i++)
                {
                    int index=i;
                    var choice=new MatchOptions();
                    Scrim.Pick(choice,i+1);
                    if(!fixedTeams){choice.scrim=null;choice.team="A";}
                    var client=clients[i]=new NativeRoom(choice,core.Catalog,false,"",internetCode:code);
                    client.Received=m=>{
                        if(m.type=="error")rejected=m.error;
                        if(m.type=="start")started[index]=m.view==geometry;
                        if(m.type=="snapshot")views[index]=m.decoded;
                    };
                }
                Wait("join",()=>clients.All(c=>c.Seats.Length==10));
                Check(!host.CanStart && host.RoomLimit==10 && host.TeamSize==5 &&
                    host.Seats.Count(s=>s.team=="A")==5 && host.Seats.Select(s=>s.id).Distinct().Count()==10 &&
                    clients.All(c=>c.RoomLimit==10 && c.TeamSize==5 && c.FixedTeams==fixedTeams && !c.DirectActive),"seats");
                using(var extra=new NativeRoom(new MatchOptions(),core.Catalog,false,"",internetCode:code))
                {
                    string error=null;
                    extra.Received=m=>{if(m.type=="error")error=m.error;};
                    Wait("overflow",()=>error!=null,extra);
                    Check(error.Contains("已满") && extra.PlayerId==null && host.Seats.Length==10,"overflow");
                }
                foreach(var client in clients)client.Ready();
                Wait("ready",()=>host.CanStart);
                options.seats=host.Seats;
                var map=core.BeginRoom(options);
                geometry=JsonUtility.ToJson(new Config{map=map});
                host.StartMatch(geometry);
                host.Publish(core);
                Wait("first frame",()=>views.All(v=>v!=null));
                for(int i=0;i<9;i++)
                {
                    string id=clients[i].PlayerId;
                    string team=options.seats.Single(s=>s.id==id).team;
                    Check(started[i] && views[i].roster.Length==10 &&
                        views[i].units.Any(u=>u.id==id && u.team==team) &&
                        views[i].units.All(u=>u.kind!="hero" || u.team==team),"team view "+i);
                    clients[i].Order(new BattleOrder{type="learn",i=0});
                }
                Wait("orders",()=>orders.Count==9);
                long before=host.SentBytes;
                int elapsed=0,sent=0;
                var timer=System.Diagnostics.Stopwatch.StartNew();
                for(int tick=1;tick<=80;tick++)
                {
                    core.Step(1);
                    if(host.PublishDue(ref elapsed,1,true)){host.Publish(core);sent++;}
                    do {Pump();}while(timer.ElapsedMilliseconds<tick*25);
                }
                if(elapsed!=0)host.Publish(core);
                Wait("last frame",()=>views.All(v=>v.time>=1.99f));
                Check(sent>=20 && sent<=40 && clients.All(c=>c.DeltaReceived>0),"pacing and deltas");
                for(int i=0;i<9;i++)Check(views[i].units.Single(u=>u.id==clients[i].PlayerId).skillLv[0]==1,"skill "+i);
                long bytes=host.SentBytes-before;
                var readings=new RoomReading[9];
                if(!live)
                {
                    Wait("network readings",()=>host.ReadMonitor(readings,Time.realtimeSinceStartup)==9 &&
                        readings.All(r=>r.Rtt>0 && r.Jitter>=0 && r.Gap>=0 && !r.Legacy && !r.Offline));
                    Check(readings.Select(r=>r.Id).Distinct().Count()==9 &&
                        clients.All(c=>c.ReadMonitor(readings,Time.realtimeSinceStartup)==0),"host only");
                }
                var guest=clients[8];
                string seat=guest.PlayerId;
                var field=typeof(NativeRoom).GetField("peers",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                var peer=((System.Collections.IList)field.GetValue(guest))[0];
                ((TcpClient)peer.GetType().GetField("socket").GetValue(peer)).Close();
                Wait("resume",()=>lost && restored && !guest.Reconnecting);
                core.Step(2);host.Publish(core);
                Wait("resume frame",()=>views.All(v=>v.time>=2.04f));
                Check(guest.PlayerId==seat && host.Seats.Length==10,"restored seat");
                if(!live)
                    Wait("fresh monitor after reconnect",()=>host.ReadMonitor(readings,Time.realtimeSinceStartup)==9 &&
                        readings.Single(r=>r.Id==seat).Rtt>0);
                Debug.Log($"RELAY_5V5_PASS live={live} fixed={fixedTeams} guests=9 overflow=blocked orders={orders.Count} recovered=true frames={sent} sentBytes2s={bytes}");
            }
            finally {foreach(var c in clients)c?.Dispose();}
        }
    }
}
#endif
