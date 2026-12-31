using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using JsonUtility=UnityEngine.JsonUtility;

namespace AshLan
{
    // Four-byte big-endian length for every frame. Only peers which advertised
    // packedSnapshots may receive a DEFLATE frame. Control messages stay JSON.
    internal static class RoomFrames
    {
        internal const int MaxSnapshot=4*1024*1024;
        internal const int MaxOrder=8192;
        const byte DeflateJson=1;
        const byte NumberedDeflateJson=2;
        const int Prefix=4;
        internal const byte ProbeKind=3,MoveKind=4,DestinationKind=5,StartKind=6,MonitorKind=7;

        // Negotiated only on the ordered public stream. Movement and probes
        // have no nested JSON, inventory, draft, or loadout fields.
        internal static byte[] Compact(int sequence,BattleOrder move=null)
        {
            var frame=new byte[move==null?9:17];
            PutSize(frame,0,frame.Length-Prefix);
            frame[4]=move==null?ProbeKind:move.type=="move"?MoveKind:DestinationKind;
            PutSize(frame,5,sequence);
            if(move!=null)
            {
                PutSize(frame,9,BitConverter.SingleToInt32Bits(move.x));
                PutSize(frame,13,BitConverter.SingleToInt32Bits(move.z));
            }
            return frame;
        }

        internal static RoomMessage Movement(byte[] body)
        {
            if(body.Length!=13 || (body[0]!=MoveKind && body[0]!=DestinationKind))
                throw new InvalidDataException("Invalid movement");
            float x=BitConverter.Int32BitsToSingle(Size(body,5)),z=BitConverter.Int32BitsToSingle(Size(body,9));
            if(float.IsNaN(x) || float.IsInfinity(x) || float.IsNaN(z) || float.IsInfinity(z))
                throw new InvalidDataException("Invalid position");
            return new RoomMessage{type="order",orderSequence=Size(body,1),
                order=new BattleOrder{type=body[0]==MoveKind?"move":"moveTo",x=x,z=z}};
        }


        internal static void PutSize(byte[] buffer,int offset,int value)
        {
            buffer[offset]=(byte)(value>>24);
            buffer[offset+1]=(byte)(value>>16);
            buffer[offset+2]=(byte)(value>>8);
            buffer[offset+3]=(byte)value;
        }

        internal static int Size(byte[] buffer,int offset=0) =>
            (buffer[offset]<<24)|(buffer[offset+1]<<16)|(buffer[offset+2]<<8)|buffer[offset+3];

        internal static byte[] Json(RoomMessage message)
        {
            var text=JsonUtility.ToJson(message);
            int count=Encoding.UTF8.GetByteCount(text);
            var frame=new byte[Prefix+count];
            PutSize(frame,0,count);
            Encoding.UTF8.GetBytes(text,0,text.Length,frame,Prefix);
            return frame;
        }

        // Body 1 retains the web/legacy format: kind, raw length, DEFLATE.
        // Body 2 adds a per-team sequence after the raw length.
        internal static byte[] Pack(string view,int sequence=0)
        {
            byte[] text=Encoding.UTF8.GetBytes(view);
            return PackBytes(text,text.Length,sequence);
        }

        internal static byte[] PackBytes(byte[] text,int count,int sequence)
        {
            if(sequence<0 || count<2 || count>MaxSnapshot)throw new InvalidDataException("Invalid room snapshot");
            using var stream=new MemoryStream(8192);
            stream.Position=Prefix+1+Prefix+(sequence>0?Prefix:0);
            using(var deflater=new DeflateStream(stream,CompressionLevel.Fastest,true))
                deflater.Write(text,0,count);
            if(stream.Length-Prefix>MaxSnapshot)throw new InvalidDataException("Room frame too large");
            var frame=stream.ToArray();
            PutSize(frame,0,frame.Length-Prefix);
            frame[Prefix]=sequence>0?NumberedDeflateJson:DeflateJson;
            PutSize(frame,Prefix+1,count);
            if(sequence>0)PutSize(frame,Prefix+1+Prefix,sequence);
            return frame;
        }

        // A mixed room shares one compression per team. Strip the counter
        // only when an older packed client needs this team's view as well.
        internal static byte[] LegacyFrame(byte[] frame)
        {
            if(frame[Prefix]==DeflateJson)return frame;
            const int start=Prefix+1+Prefix;
            var legacy=new byte[frame.Length-Prefix];
            PutSize(legacy,0,legacy.Length-Prefix);
            legacy[Prefix]=DeflateJson;
            Buffer.BlockCopy(frame,Prefix+1,legacy,Prefix+1,Prefix);
            Buffer.BlockCopy(frame,start+Prefix,legacy,start,legacy.Length-start);
            return legacy;
        }

        internal static bool IsPacked(byte[] body) =>
            body.Length>0 && (body[0]==DeflateJson || body[0]==NumberedDeflateJson);

        internal static int Sequence(byte[] body)
        {
            if(body[0]!=NumberedDeflateJson)return 0;
            if(body.Length<=1+2*Prefix || Size(body,1+Prefix)<=0)
                throw new InvalidDataException("Invalid snapshot sequence");
            return Size(body,1+Prefix);
        }

        internal static byte[] PackStart(RoomMessage start)
        {
            var frame=Pack(JsonUtility.ToJson(start));
            frame[4]=StartKind;
            return frame;
        }

        internal static RoomMessage Read(byte[] body,bool guest)
        {
            if(guest && body.Length>0 && body[0]==StartKind)
            {
                body[0]=DeflateJson;
                var message=JsonUtility.FromJson<RoomMessage>(Unpack(body));
                if(message?.type!="start")throw new InvalidDataException("Invalid start");
                return message;
            }
            if(!IsPacked(body))
                return JsonUtility.FromJson<RoomMessage>(Encoding.UTF8.GetString(body))
                    ?? throw new InvalidDataException("Invalid room message");
            if(!guest)throw new InvalidDataException("Unexpected packed snapshot");
            return new RoomMessage{type="snapshot",packedSnapshots=true,snapshotSequence=Sequence(body),view=Unpack(body)};
        }

        internal static string Unpack(byte[] body) => Encoding.UTF8.GetString(Inflate(body));

        internal static byte[] Inflate(byte[] body)
        {
            if(body.Length<=1+Prefix || !IsPacked(body))throw new InvalidDataException("Invalid packed snapshot");
            int size=Size(body,1);
            if(size<2 || size>MaxSnapshot)throw new InvalidDataException("Invalid snapshot size");
            int start=1+Prefix+(Sequence(body)>0?Prefix:0);
            using var source=new MemoryStream(body,start,body.Length-start,false);
            using var inflater=new DeflateStream(source,CompressionMode.Decompress);
            var text=new byte[size];
            for(int offset=0;offset<size;)
            {
                int count=inflater.Read(text,offset,size-offset);
                if(count==0)throw new InvalidDataException("Incomplete snapshot");
                offset+=count;
            }
            if(inflater.ReadByte()!=-1)throw new InvalidDataException("Excess snapshot data");
            return text;
        }
    }
}
