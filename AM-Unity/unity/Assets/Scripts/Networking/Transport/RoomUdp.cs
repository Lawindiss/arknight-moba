using System;
using System.Net;
using System.Threading;
using LiteNetLib;
using UnityEngine;

namespace AshLan
{
    // Independent compressed team snapshots. Unreliable packets must fit the
    // initial MTU. Only one bounded assembly survives, never retransmit an old tick.
    internal sealed class SnapshotParts
    {
        internal const int Payload=960, Header=9, Limit=Payload*32;
        int sequence,remaining;
        uint mask;
        byte[] body;

        public byte[] Read(byte[] data,int offset,int count,bool start=false)
        {
            if(count<=Header || count>Header+Payload)return null;
            int seq=RoomFrames.Size(data,offset),size=RoomFrames.Size(data,offset+4);
            int index=data[offset+8],at=index*Payload;
            if(seq<=0 || seq<sequence || size<=9 || size>Limit ||
                at>=size || count-Header!=Math.Min(Payload,size-at))return null;
            if(seq!=sequence)
            {
                sequence=seq;
                body=new byte[size];
                remaining=size;
                mask=0;
            }
            uint bit=1u<<index;
            if(body==null || size!=body.Length || (mask&bit)!=0)return null;
            mask|=bit;
            Buffer.BlockCopy(data,offset+Header,body,at,count-Header);
            remaining-=count-Header;
            if(remaining!=0)return null;
            var complete=body;
            body=null;
            if(start)return complete[0]==RoomFrames.StartKind?complete:null;
            return complete[0]==2 && RoomFrames.Size(complete,5)==seq?complete:null;
        }
    }

    public sealed partial class NativeRoom
    {
        NetManager udp;
        readonly SnapshotParts parts=new SnapshotParts();
        NetPeer server;
        byte[] newestUdp;
        readonly byte[] receipt=new byte[4];
        public int UdpFramesReceived { get; private set; }
        long udpFramesSent;
        public long UdpOnlyFrames => Interlocked.Read(ref udpFramesSent);

        sealed class StreamLink
        {
            public readonly NetPeer remote;
            public volatile int confirmed,lastSent;
            // Only the publishing thread uses this scratch buffer. LiteNetLib
            // copies the caller's bytes into its own packet before returning.
            readonly byte[] chunk=new byte[SnapshotParts.Header+SnapshotParts.Payload];
            public StreamLink(NetPeer remote){this.remote=remote;}

            public bool Send(NativeRoom room,byte[] frame,int sequence)
            {
                int length=frame.Length-4;
                if(length>SnapshotParts.Limit || remote.ConnectionState!=ConnectionState.Connected)return false;
                int proof=confirmed;
                bool healthy=proof>0 && sequence-proof<=5;
                if(!healthy && lastSent>0 && sequence-lastSent<5)return false;
                try
                {
                    lastSent=sequence;
                    RoomFrames.PutSize(chunk,0,sequence);
                    RoomFrames.PutSize(chunk,4,length);
                    for(int pos=0;pos<length;pos+=SnapshotParts.Payload)
                    {
                        int n=Math.Min(SnapshotParts.Payload,length-pos);
                        chunk[8]=(byte)(pos/SnapshotParts.Payload);
                        Buffer.BlockCopy(frame,4+pos,chunk,SnapshotParts.Header,n);
                        remote.Send(chunk,0,n+SnapshotParts.Header,DeliveryMethod.Unreliable);
                        Interlocked.Add(ref room.sentBytes,n+SnapshotParts.Header);
                    }
                    if(healthy)Interlocked.Increment(ref room.udpFramesSent);
                    return healthy;
                }
                catch(Exception){return false;}
            }
        }

        void StartUdp(bool loopback)
        {
            var events=new EventBasedNetListener();
            events.ConnectionRequestEvent+=request=>
            {
                if(Host && request.Data.AvailableBytes==34 && request.Data.TryGetString(out var key))
                {
                    foreach(var peer in peers)
                    {
                        if(string.IsNullOrEmpty(peer.udpKey) || peer.udpKey!=key ||
                            !((IPEndPoint)peer.socket.Client.RemoteEndPoint).Address.Equals(request.RemoteEndPoint.Address))continue;
                        var remote=request.Accept();
                        if(remote!=null)
                        {
                            peer.udpKey=null;
                            peer.link=new StreamLink(remote);
                        }
                        return;
                    }
                }
                request.Reject();
            };
            events.NetworkReceiveEvent+=(remote,reader,channel,method)=>
            {
                if(method!=DeliveryMethod.Unreliable)return;
                int n=reader.AvailableBytes;
                if(Host)
                {
                    if(n!=4)return;
                    int ack=RoomFrames.Size(reader.RawData,reader.UserDataOffset);
                    foreach(var peer in peers)
                    {
                        var link=peer.link;
                        if(link!=null && ReferenceEquals(link.remote,remote) && ack>link.confirmed && ack<=link.lastSent)
                            link.confirmed=ack;
                    }
                    return;
                }
                if(!ReferenceEquals(remote,server) || !Playing || Reconnecting)return;
                Interlocked.Add(ref receivedBytes,n);
                var complete=parts.Read(reader.RawData,reader.UserDataOffset,n);
                if(complete==null)return;
                int sequence=RoomFrames.Sequence(complete);
                RoomFrames.PutSize(receipt,0,sequence);
                remote.Send(receipt,DeliveryMethod.Unreliable);
                if(sequence>receivedSnapshot)newestUdp=complete;
            };
            udp=new NetManager(events){AutoRecycle=true,IPv6Enabled=false,UpdateTime=4};
            try
            {
                if(!udp.Start(loopback?IPAddress.Loopback:IPAddress.Any,IPAddress.IPv6Any,Host?RoomPort:0))StopUdp();
            }
            catch(Exception){StopUdp();}
        }

        void ConnectUdp(Peer peer,string key)
        {
            if(udp==null || key?.Length!=32 || !peer.numbered)return;
            try{server=udp.Connect((IPEndPoint)peer.socket.Client.RemoteEndPoint,key);}
            catch(Exception){StopUdp();}
        }

        void PumpUdp()
        {
            if(udp==null)return;
            byte[] packet;
            try
            {
                udp.PollEvents();
                packet=newestUdp;
                newestUdp=null;
                if(packet==null || peers.Count!=1 || RoomFrames.Sequence(packet)<=receivedSnapshot)return;
            }
            catch(Exception e)
            {
                Debug.LogWarning("UDP disabled, continuing on TCP: "+e.Message);
                StopUdp();
                return;
            }
            try
            {
                if(ReceiveSnapshot(peers[0],packet))UdpFramesReceived++;
            }
            catch(System.IO.InvalidDataException)
            {
                // Damaged UDP data must not tear down a healthy TCP room.
                StopUdp();
                peers[0].Send(new RoomMessage{type="resync",snapshotSequence=receivedSnapshot});
            }
        }

        void StopUdp()
        {
            foreach(var peer in peers)peer.link=null;
            newestUdp=null;
            server=null;
            var manager=udp;
            udp=null;
            manager?.Stop();
        }
    }
}
