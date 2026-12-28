using System;
using System.IO;
using UnityEngine;

namespace AshLan
{
    // One meter per negotiated socket. Only the main-thread room pump touches it.
    // A probe carries a sequence, never a player id or a wall-clock timestamp.
    internal sealed class PeerMonitor
    {
        const float Timeout=4f;
        int serial,frames,peak;
        float sent=-10,received=-1,window,lastView=-1,lastReply=-10;
        bool pending;
        internal int Rtt {get;private set;}=-1;
        internal int Jitter {get;private set;}=-1;
        internal int Fps {get;private set;}=-1;
        internal int Gap {get;private set;}=-1;
        internal bool Stale(float now)=>now-(received<0?window:received)>=Timeout;
        internal PeerMonitor(float now,int frame){StartMatch(now,frame);}

        internal void StartMatch(float now,int frame)
        {
            window=now;
            frames=frame;
            peak=-1;
            lastView=-1;
        }

        internal void Presented(float now)
        {
            if(lastView>=0)peak=Math.Max(peak,Milliseconds(now-lastView));
            lastView=now;
        }

        static int Milliseconds(float seconds)=>Mathf.Clamp(Mathf.RoundToInt(seconds*1000),0,60000);

        static byte[] Packet(int seq,int extra)
        {
            var frame=new byte[9+extra];
            RoomFrames.PutSize(frame,0,frame.Length-4);
            frame[4]=RoomFrames.MonitorKind;
            RoomFrames.PutSize(frame,5,seq);
            return frame;
        }

        internal byte[] Request(float now)
        {
            if(now-sent<(pending?Timeout:1f))return null;
            sent=now;
            pending=true;
            return Packet(++serial,0);
        }

        internal byte[] Reply(byte[] wire,float now,int frame)
        {
            if(wire.Length!=5)throw new InvalidDataException("Invalid monitor request");
            if(now-lastReply<.25f)return null;
            lastReply=now;
            float elapsed=now-window;
            int fps=elapsed<.5f?-1:Mathf.Clamp(Mathf.RoundToInt((frame-frames)/elapsed),0,1000);
            // Include ongoing stalls, even when there has been no new view yet.
            if(lastView>=0)peak=Math.Max(peak,Milliseconds(now-lastView));
            var reply=Packet(RoomFrames.Size(wire,1),8);
            RoomFrames.PutSize(reply,9,fps);
            RoomFrames.PutSize(reply,13,peak);
            frames=frame;window=now;peak=-1;
            return reply;
        }

        internal void Accept(byte[] wire,float now)
        {
            if(wire.Length!=13)throw new InvalidDataException("Invalid monitor reply");
            if(!pending || RoomFrames.Size(wire,1)!=serial || now-sent>=Timeout)return;
            int fps=RoomFrames.Size(wire,5),gap=RoomFrames.Size(wire,9);
            Fps=fps>=0 && fps<=1000?fps:-1;
            Gap=gap>=0 && gap<=60000?gap:-1;
            int sample=Math.Max(1,Milliseconds(now-sent));
            Jitter=Rtt<0 || Stale(now)?-1:Math.Abs(sample-Rtt);
            Rtt=sample;received=now;pending=false;
        }
    }

    internal struct RoomReading
    {
        internal string Id,Name,Team,Route;
        internal bool Offline,Legacy,Stale;
        internal int Rtt,Jitter,Direct,Gap,Fps;
    }

    public sealed partial class NativeRoom
    {
        // Seat order stays stable across socket replacement. A lost battle
        // seat remains visible but cannot inherit its previous measurements.
        internal int ReadMonitor(RoomReading[] rows,float now)
        {
            if(!Host || trainingDuel)return 0;
            int n=0;
            foreach(var seat in seats)
            {
                if(seat.id==PlayerId || seat.bot || n>=rows.Length)continue;
                Peer peer=null;
                foreach(var candidate in peers)if(candidate.id==seat.id){peer=candidate;break;}
                var meter=peer?.monitor;
                bool stale=meter?.Stale(now)==true;
                bool fresh=meter!=null && !stale;
                bool directUp=peer?.direct?.Active==true;
                var link=peer?.link;
                bool lanUdp=link!=null && link.confirmed>0 && link.lastSent-link.confirmed<=5;
                rows[n++]=new RoomReading{
                    Id=seat.id,Name=seat.name,Team=seat.team,Offline=peer==null,Legacy=peer!=null && meter==null,
                    Stale=stale,Route=peer==null?"—":tunnel==null?(lanUdp?"局域 UDP":"局域 TCP"):
                        directUp?(tunnel.Domestic?"国内 + UDP":"普通 + UDP"):RelayName,
                    Rtt=fresh?meter.Rtt:-1,Jitter=fresh?meter.Jitter:-1,
                    Direct=directUp && peer.direct.PingMs>0?peer.direct.PingMs:-1,
                    Gap=fresh && Playing?meter.Gap:-1,Fps=fresh?meter.Fps:-1
                };
            }
            return n;
        }
    }
}
