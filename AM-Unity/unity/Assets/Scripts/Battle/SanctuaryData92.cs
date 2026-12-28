#if UNITY_STANDALONE_WIN
using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace AshLan
{
    // This is a local, fixed-size review resource. Never trust a room message, an imported map or a preference here.
    internal static class Sanctuary92
    {
        internal const string Id="sanctuary-forest-185",Root="Sanctuary92/";
        internal const string Title="圣堂遗迹 · 拉特兰 · 圣城之巅";
        internal static readonly bool Review=Array.Exists(Environment.GetCommandLineArgs(),
            arg=>string.Equals(arg,"-sanctuaryReview92",StringComparison.OrdinalIgnoreCase));

        internal static byte[] Inflate(byte[] gzip,int size,string digest)
        {
            if(gzip==null || gzip.Length<20 || gzip.Length>size+1024)throw Damaged();
            var bytes=new byte[size];
            using(var raw=new MemoryStream(gzip,false))
            using(var dec=new GZipStream(raw,CompressionMode.Decompress))
            {
                for(int i=0;i<size;)
                {
                    int count=dec.Read(bytes,i,size-i);
                    if(count==0)throw Damaged();
                    i+=count;
                }
                if(dec.ReadByte()!=-1)throw Damaged();
            }
            using(var sha=SHA256.Create())
            {
                var actual=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
                if(!string.Equals(actual,digest,StringComparison.OrdinalIgnoreCase))throw Damaged();
            }
            return bytes;
        }
        internal static InvalidDataException Damaged()=>new InvalidDataException("标准圣堂资源缺失或不匹配，已取消本局");
        internal static byte[] Envelope(string options,byte[] map)
        {
            var raw=Inflate(map,2672027,"96886b54904a80523d1b5c891807cd772bd2721a10f5b9518743922861d19416");
            // Avoid a second multi-megabyte UTF-16 copy in managed memory.
            var head=Encoding.UTF8.GetBytes("{\"options\":"+options+",\"layer\":");
            var packet=new byte[head.Length+raw.Length+2];
            Buffer.BlockCopy(head,0,packet,0,head.Length);
            Buffer.BlockCopy(raw,0,packet,head.Length,raw.Length);
            packet[packet.Length-2]=(byte)'}';
            return packet;
        }

        // Little-endian, 28 bytes per GPU vertex. Bounds stored in the same float coordinates as gameplay.
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential,Pack=4)]
        internal struct Vertex
        {
            public float x,y,z;
            public uint normal,color;
            public float u,v;
        }

        internal sealed class Part
        {
            internal int kind,count,offset;
            internal ushort[] indices;
            internal readonly float[] bounds=new float[6];
        }
        internal sealed class Geometry
        {
            internal readonly byte[] vertices;
            internal readonly Part[] parts;
            internal readonly int maxVertices;
            // A single scratch array avoids per-tile allocations and any byte-vs-vertex ambiguity in Unity.
            internal void CopyVertices(Part p,Vertex[] scratch)
            {
                var dst=System.Runtime.InteropServices.MemoryMarshal.AsBytes(new Span<Vertex>(scratch,0,p.count));
                if(dst.Length!=28*p.count)throw Damaged();
                new ReadOnlySpan<byte>(vertices,p.offset,dst.Length).CopyTo(dst);
            }
            internal Geometry(byte[] gzip)
            {
                vertices=Inflate(gzip,22929456,"3a6fb851b9681149895e333850084ad48cc5298192a722f9a29e1e242f50cef3");
                using(var reader=new BinaryReader(new MemoryStream(vertices,false)))
                {
                    if(!BitConverter.IsLittleEndian || Encoding.ASCII.GetString(reader.ReadBytes(8))!="MOBA92C1")throw Damaged();
                    int groups=reader.ReadInt32(),total=reader.ReadInt32();
                    if(groups!=152 || total!=399776)throw Damaged();
                    parts=new Part[groups];
                    for(int i=0;i<groups;i++)
                    {
                        var part=parts[i]=new Part{kind=reader.ReadInt32(),count=reader.ReadInt32()};
                        int n=reader.ReadInt32();
                        if((uint)part.kind>=9 || part.count<3 || part.count>65534 || n<3 || n%3!=0 || n>total*3)throw Damaged();
                        for(int d=0;d<6;d++)part.bounds[d]=reader.ReadSingle();
                        maxVertices=Math.Max(maxVertices,part.count);
                        part.offset=(int)reader.BaseStream.Position;
                        reader.BaseStream.Position+=28*part.count;
                        part.indices=new ushort[n];
                        Buffer.BlockCopy(vertices,(int)reader.BaseStream.Position,part.indices,0,2*n);
                        reader.BaseStream.Position+=2*n+2*(n%2);
                        total-=n/3;
                    }
                    if(total!=0 || reader.BaseStream.Position!=vertices.Length)throw Damaged();
                }
            }
        }
    }
}
#endif
