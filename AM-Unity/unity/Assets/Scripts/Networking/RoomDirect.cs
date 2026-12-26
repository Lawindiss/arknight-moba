using System;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace AshLan
{
    // Optional, one ephemeral UDP socket per consenting pair. Control, seat
    // ownership and reliable orders stay on the room stream. A lost datagram
    // never invalidates the stream and no remote address is persisted.
    internal sealed class RoomDirect : IDisposable
    {
        const int Tag=32,Header=Tag+1;
        const byte Probe=1,Echo=2,View=3,Order=4,Start=5;
        readonly bool host;
        readonly int round;
        EndPoint source=new IPEndPoint(IPAddress.Any,0);
        readonly string ticket,nonce=Guid.NewGuid().ToString("N");
        readonly byte[] read=new byte[1400],write=new byte[1200];
        readonly object gate=new object();
        readonly SnapshotParts parts=new SnapshotParts(),starts=new SnapshotParts();
        readonly Task<IPEndPoint> mapping;
        readonly UdpClient udp;
        IPEndPoint remote;
        HMACSHA256 sender,receiver;
        bool offered;
        volatile bool verified,closed;
        int serial,attempts;
        float sentAt=-10,lastReply=-10,lastEcho=-10,offeredAt;
        internal bool Active=>verified && !closed;
        internal bool Closed=>closed;
        internal int PingMs {get;private set;}
        internal int Received {get;private set;}

        internal RoomDirect(bool host,string ticket,bool testLocal=false,int round=0)
        {
            this.host=host;this.round=round;
            this.ticket=ticket;
            udp=new UdpClient(new IPEndPoint(testLocal?IPAddress.Loopback:IPAddress.Any,0));
            mapping=testLocal?Task.FromResult((IPEndPoint)udp.Client.LocalEndPoint):Task.Run(Map);
            localOnly=testLocal;
        }
        readonly bool localOnly;

        static bool Public(IPAddress a)
        {
            if(a.AddressFamily!=AddressFamily.InterNetwork)return false;
            var b=a.GetAddressBytes();
            return b[0]>0 && b[0]<224 && b[0]!=10 && b[0]!=127 &&
                !(b[0]==100 && (b[1]&192)==64) && !(b[0]==169 && b[1]==254) &&
                !(b[0]==172 && b[1]>=16 && b[1]<=31) &&
                !(b[0]==192 && (b[1]==168 || b[1]==0 || b[1]==88)) &&
                !(b[0]==198 && (b[1]==18 || b[1]==19 || (b[1]==51 && b[2]==100))) &&
                !(b[0]==203 && b[1]==0 && b[2]==113);
        }

        // One socket owns both STUN transactions and the subsequent game
        // packets. Start the second provider only if the first is slow.
        static async Task<IPEndPoint> Resolve(string name,int port)
        {
            try
            {
                var ips=await Dns.GetHostAddressesAsync(name).ConfigureAwait(false);
                var ip=Array.Find(ips,a=>a.AddressFamily==AddressFamily.InterNetwork);
                return ip==null?null:new IPEndPoint(ip,port);
            }
            catch(SocketException){return null;}
        }

        static IPEndPoint Binding(byte[] response,byte[] request)
        {
            if(response.Length<32 || response[0]!=1 || response[1]!=1 ||
                response[2]*256+response[3]!=response.Length-20 ||
                !CryptographicOperations.FixedTimeEquals(response.AsSpan(4,16),request.AsSpan(4,16)))return null;
            for(int p=20;p+4<=response.Length;)
            {
                int n=response[p+2]*256+response[p+3];
                if(p+4+n>response.Length)return null;
                if(response[p]==0 && response[p+1]==32 && n==8 && response[p+5]==1)
                {
                    int port=(response[p+6]*256+response[p+7])^0x2112;
                    var addr=new byte[4];
                    for(int j=0;j<4;j++)addr[j]=(byte)(response[p+8+j]^request[4+j]);
                    var mapped=new IPAddress(addr);
                    if(port>=1024 && Public(mapped))return new IPEndPoint(mapped,port);
                }
                p+=4+((n+3)&~3);
            }
            return null;
        }

        IPEndPoint Map()
        {
            try
            {
                var lookups=new[]{Resolve("stun.cloudflare.com",3478),Resolve("stun.l.google.com",19302)};
                var requests=new[]{new byte[20],new byte[20]};
                using(var rng=RandomNumberGenerator.Create())
                foreach(var req in requests)
                {
                    rng.GetBytes(req);
                    RoomFrames.PutSize(req,0,65536);
                    RoomFrames.PutSize(req,4,0x2112a442);
                }
                var clock=System.Diagnostics.Stopwatch.StartNew();
                int[] due={0,300},tries={0,0};
                while(!closed && clock.ElapsedMilliseconds<4200)
                {
                    int now=(int)clock.ElapsedMilliseconds;
                    for(int i=0;i<2;i++)
                    {
                        if(tries[i]>=3 || now<due[i] || lookups[i].Status!=TaskStatus.RanToCompletion ||
                            lookups[i].Result==null)continue;
                        due[i]=now+(600<<tries[i]++);
                        try {udp.Send(requests[i],20,lookups[i].Result);}
                        catch(SocketException) {}
                    }
                    if(tries[0]+tries[1]==0){System.Threading.Thread.Sleep(20);continue;}
                    if(!udp.Client.Poll(60000,SelectMode.SelectRead))continue;
                    IPEndPoint from=null;
                    byte[] result;
                    try {result=udp.Receive(ref from);}
                    catch(SocketException){continue;}
                    for(int i=0;i<2;i++)
                    {
                        if(tries[i]==0 || !from.Equals(lookups[i].Result))continue;
                        var mapped=Binding(result,requests[i]);
                        if(mapped!=null)return mapped;
                    }
                }
            }
            catch(Exception) {}
            return null;
        }

        internal void Accept(RoomMessage offer)
        {
            if(remote!=null || closed || offer.name==nonce || offer.basis<1024 || offer.basis>65535 ||
                !Guid.TryParseExact(offer.name,"N",out _) || !IPAddress.TryParse(offer.view,out var ip) ||
                !(localOnly?ip.Equals(IPAddress.Loopback):Public(ip)))return;
            remote=new IPEndPoint(ip,offer.basis);
            byte[] Key(string first,string second)=>Encoding.ASCII.GetBytes("ash-direct-v1/"+ticket+"/"+first+"/"+second);
            sender=new HMACSHA256(Key(nonce,offer.name));
            receiver=new HMACSHA256(Key(offer.name,nonce));
        }

        void Send(byte kind,int size)
        {
            write[Tag]=kind;
            var hash=sender.ComputeHash(write,Tag,size+1);
            Buffer.BlockCopy(hash,0,write,0,Tag);
            udp.Send(write,Header+size,remote);
        }

        // A second copy over the authenticated route can beat the relay.
        internal void StartEarly(byte[] frame)
        {
            if(host && Active)Mirror(frame,1,true);
        }

        // Called from the host simulation thread or guest input thread.
        internal void Mirror(byte[] frame,int sequence,bool start=false)
        {
            if(!Active)return;
            int size=frame.Length-4;
            if(host?size>SnapshotParts.Limit:size>1024)return;
            lock(gate)
            {
                if(!Active)return;
                try
                {
                    if(!host)
                    {
                        Buffer.BlockCopy(frame,4,write,Header,size);
                        Send(Order,size);
                        return;
                    }
                    RoomFrames.PutSize(write,Header,sequence);
                    RoomFrames.PutSize(write,Header+4,size);
                    for(int p=0;p<size;p+=SnapshotParts.Payload)
                    {
                        int count=Math.Min(size-p,SnapshotParts.Payload);
                        write[Header+8]=(byte)(p/SnapshotParts.Payload);
                        Buffer.BlockCopy(frame,p+4,write,Header+9,count);
                        Send(start?Start:View,9+count);
                    }
                }
                catch(Exception){verified=false;}
            }
        }

        void Signal(byte kind,int id)
        {
            lock(gate)
            {
                RoomFrames.PutSize(write,Header,id);
                Send(kind,4);
            }
        }

        internal void Pump(float now,Action<RoomMessage> offer,Action<byte[]> deliver)
        {
            if(closed || !mapping.IsCompleted)return;
            try
            {
                if(!offered)
                {
                    var address=mapping.Result;
                    if(address==null){Dispose();return;}
                    udp.Client.Blocking=false;
                    offered=true;
                    offeredAt=now;
                    offer(new RoomMessage{type="route",roomProtocol=round,name=nonce,view=address.Address.ToString(),basis=address.Port});
                }
                if(remote==null)
                {
                    if(now-offeredAt>15)Dispose();
                    return;
                }
                if(now-lastReply>3)verified=false;
                if(now-sentAt>(verified?1:attempts<4?.22f:attempts<9?.65f:1.25f))
                {
                    if(attempts>=12){Dispose();return;}
                    attempts++;
                    Signal(Probe,++serial);
                    sentAt=now;
                }
                for(int i=0;i<48 && udp.Available>0;i++)
                {
                    int n=udp.Client.ReceiveFrom(read,ref source);
                    if(n<=Header || n>write.Length)continue;
                    var from=(IPEndPoint)source;
                    if(!from.Address.Equals(remote.Address) || from.Port<1024)continue;
                    var mac=receiver.ComputeHash(read,Tag,n-Tag);
                    if(!CryptographicOperations.FixedTimeEquals(mac,read.AsSpan(0,Tag)))continue;
                    byte kind=read[Tag];
                    // Some mobile NATs assign a different external port for the
                    // peer than for STUN. Use only a signed probe on the same IP
                    // while unverified, then require a fresh return challenge.
                    if(from.Port!=remote.Port)
                    {
                        if(verified || kind!=Probe || n!=Header+4 || localOnly)continue;
                        lock(gate)remote=new IPEndPoint(from.Address,from.Port);
                        serial++;
                        sentAt=-10;
                    }
                    if(kind==Probe && n==Header+4 && now-lastEcho>.15f)
                    {
                        lastEcho=now;
                        Signal(Echo,RoomFrames.Size(read,Header));
                    }
                    else if(kind==Echo && n==Header+4 && RoomFrames.Size(read,Header)==serial && lastReply<sentAt)
                    {
                        PingMs=Math.Max(1,(int)((now-sentAt)*1000));
                        verified=true;
                        attempts=0;
                        lastReply=now;
                    }
                    else if(verified && host && kind==Order && n<=Header+1024 && n>=Header+2)
                    {
                        var body=new byte[n-Header];
                        Buffer.BlockCopy(read,Header,body,0,body.Length);
                        Received++;
                        deliver(body);
                    }
                    else if(verified && !host && (kind==View || kind==Start))
                    {
                        var body=kind==Start?starts.Read(read,Header,n-Header,true):parts.Read(read,Header,n-Header);
                        if(body!=null){Received++;deliver(body);}
                    }
                }
            }
            catch(Exception){Dispose();}
        }

        public void Dispose()
        {
            lock(gate)
            {
                if(closed)return;
                closed=true;
                udp.Close();
                sender?.Dispose();
                receiver?.Dispose();
            }
        }
    }
}
