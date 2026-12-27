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

        static void PutSize(byte[] buffer,int offset,int value)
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
            int size=Encoding.UTF8.GetByteCount(view);
            if(sequence<0 || size<2 || size>MaxSnapshot)throw new InvalidDataException("Invalid room snapshot");
            // The temporary UTF-8 input is consumed synchronously by Write.
            // Never pool the packet held by recovery, peer queues or WriteAsync.
            var pool=size<=128*1024 ? System.Buffers.ArrayPool<byte>.Shared : null;
            byte[] text=pool!=null ? pool.Rent(size) : new byte[size];
            using var stream=new MemoryStream(8192);
            try
            {
                Encoding.UTF8.GetBytes(view,0,view.Length,text,0);
                stream.Position=Prefix+1+Prefix+(sequence>0?Prefix:0);
                using(var deflater=new DeflateStream(stream,CompressionLevel.Fastest,true))
                    deflater.Write(text,0,size);
            }
            finally
            {
                // Private hex offers must not remain in a shared rental.
                pool?.Return(text,clearArray:true);
            }
            if(stream.Length-Prefix>MaxSnapshot)throw new InvalidDataException("Room frame too large");
            var frame=stream.ToArray();
            PutSize(frame,0,frame.Length-Prefix);
            frame[Prefix]=sequence>0?NumberedDeflateJson:DeflateJson;
            PutSize(frame,Prefix+1,size);
            if(sequence>0)PutSize(frame,Prefix+1+Prefix,sequence);
            return frame;
        }

        // Private seat sequence numbers diverge when a guest reconnects. The
        // queued payload is immutable: never edit bytes held by another writer.
        internal static byte[] SequenceFor(byte[] numbered,int next)
        {
            const int offset=Prefix+1+Prefix;
            if(next<1 || numbered.Length<=offset+Prefix || numbered[Prefix]!=NumberedDeflateJson)
                throw new InvalidDataException("Expected numbered room frame");
            if(Size(numbered,offset)==next)return numbered;
            byte[] copy=(byte[])numbered.Clone();
            PutSize(copy,offset,next);
            return copy;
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

        internal static RoomMessage Read(byte[] body,bool guest)
        {
            if(!IsPacked(body))
                return JsonUtility.FromJson<RoomMessage>(Encoding.UTF8.GetString(body))
                    ?? throw new InvalidDataException("Invalid room message");
            if(!guest)throw new InvalidDataException("Unexpected packed snapshot");
            return new RoomMessage{type="snapshot",packedSnapshots=true,snapshotSequence=Sequence(body),view=Unpack(body)};
        }

        internal static string Unpack(byte[] body)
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
            return Encoding.UTF8.GetString(text);
        }
    }
}
