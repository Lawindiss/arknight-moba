#if UNITY_STANDALONE_WIN
using System;
using System.IO;
using UnityEngine;

namespace AshLan
{
    // The Blender exporter collapses all material slots into vertex colours.
    // Rigid motion classes are packed into UV0, with no per-instance skeleton.
    internal sealed class GuardianGeometry
    {
        public readonly Mesh mesh;
        public readonly Vector3[] barrels;
        const int Rays=9, FlashVertices=Rays*2+2;

        // The worker only touches the detached byte[] and value types. Keep
        // Unity objects and mesh upload on the main thread, at first use.
        internal sealed class Decoded
        {
            internal readonly Vector3[] barrels=new Vector3[2];
            internal readonly Vector3[] pos,normal;
            internal readonly Color32[] tint;
            internal readonly Vector2[] surface;
            internal readonly int[] tris;

            internal Decoded(byte[] raw)
            {
                using var input=new BinaryReader(new MemoryStream(raw,false));
                if(input.ReadUInt32()!=0x31314d46)throw new InvalidDataException("Guardian mesh format");
                int count=input.ReadInt32(),length=input.ReadInt32();
                if(count<1 || count>250000 || length<3 || length%3!=0 || length>900000)
                    throw new InvalidDataException("Guardian geometry size");
                Vector3 ReadPoint()=>new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                for(int j=0;j<2;j++)barrels[j]=ReadPoint();
                // FM11 is little endian: 36-byte header, then 20 bytes per
                // packed vertex and one contiguous Int32 index buffer.
                const int header=36, stride=20;
                int indicesAt=header+count*stride;
                if(!BitConverter.IsLittleEndian || raw.Length!=indicesAt+length*sizeof(int))
                    throw new InvalidDataException("Guardian geometry layout");
                int total=count+2*FlashVertices;
                pos=new Vector3[total];normal=new Vector3[total];
                tint=new Color32[total];surface=new Vector2[total];
                tris=new int[length+2*Rays*12];
                for(int i=0;i<count;i++)
                {
                    int v=header+i*stride;
                    pos[i]=new Vector3(BitConverter.ToSingle(raw,v),BitConverter.ToSingle(raw,v+4),BitConverter.ToSingle(raw,v+8));
                    normal[i]=new Vector3(unchecked((sbyte)raw[v+12]),unchecked((sbyte)raw[v+13]),unchecked((sbyte)raw[v+14]))/127f;
                    tint[i]=new Color32(raw[v+15],raw[v+16],raw[v+17],255);
                    surface[i]=new Vector2(raw[v+18],raw[v+19]);
                }
                Buffer.BlockCopy(raw,indicesAt,tris,0,length*sizeof(int));

                // Two tapered flash stars, collapsed at the muzzle when inactive.
                for(int j=0;j<2;j++)
                {
                    int root=count+FlashVertices*j;
                    void V(int index,Vector3 local,Color32 color)
                    {
                        pos[index]=local;normal[index]=Vector3.back;tint[index]=color;
                        surface[index]=new Vector2(5+j,5);
                    }
                    V(root,Vector3.zero,new Color32(255,206,81,255));
                    V(root+1,Vector3.down*1.74f,new Color32(255,240,155,255));
                    for(int k=0;k<2*Rays;k++)
                    {
                        float angle=Mathf.PI*k/Rays;
                        var spoke=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                        int i=k+root+2, next=root+2+(k+1)%(2*Rays);
                        bool ray=(k&1)==0;
                        V(i,Vector3.down*.38f+spoke*(ray?.83f:.26f),
                            ray?new Color32(255,129,27,255):new Color32(255,255,249,255));
                        tris[length++]=root;tris[length++]=i;tris[length++]=next;
                        tris[length++]=root+1;tris[length++]=next;tris[length++]=i;
                    }
                }
            }
        }

        internal GuardianGeometry(Decoded decoded)
        {
            var pos=decoded.pos;
            var normal=decoded.normal;
            var surface=decoded.surface;
            var tint=decoded.tint;
            var tris=decoded.tris;
            int total=pos.Length;
            barrels=decoded.barrels;
            mesh=new Mesh{name="Faith / shared armour"};
            if(total>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices=pos;mesh.colors32=tint;mesh.normals=normal;mesh.uv=surface;mesh.triangles=tris;
            // Includes lifted weapons, light wings and both muzzle effects.
            mesh.bounds=new Bounds(new Vector3(0,4.5f,-2.25f),new Vector3(8,10,10.5f));
            mesh.UploadMeshData(true);
        }
    }
}
#endif
