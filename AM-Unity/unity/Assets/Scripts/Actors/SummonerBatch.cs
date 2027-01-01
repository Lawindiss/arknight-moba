using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshLan
{
    // Two dynamic meshes per battlefield. World positions let us batch floor paint,
    // curved ribbon strips and shell panels without instantiating effect prefabs.
    internal sealed class SummonerBatch : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Point
        {
            public Vector3 p, normal;
            public Color32 color;
            public Vector2 uv;
            public Vector4 stage;
        }

        readonly Mesh mesh;
        readonly GameObject root;
        readonly MeshRenderer draw;
        readonly Point[] stream;
        int count;
        const MeshUpdateFlags NoScan = MeshUpdateFlags.DontRecalculateBounds |
            MeshUpdateFlags.DontValidateIndices;
        static readonly Bounds World = new Bounds(Vector3.zero, Vector3.one*1600);
        internal int Quads => count/4;

        internal SummonerBatch(Transform parent, Material material, string name, int order, int capacity)
        {
            root=new GameObject(name);
            root.transform.SetParent(parent, true);
            mesh=new Mesh { name=name };
            mesh.MarkDynamic();
            root.AddComponent<MeshFilter>().sharedMesh=mesh;
            draw=root.AddComponent<MeshRenderer>();
            draw.sharedMaterial=material;
            draw.sortingOrder=order;
            draw.shadowCastingMode=ShadowCastingMode.Off;
            draw.receiveShadows=false;
            draw.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            draw.lightProbeUsage=LightProbeUsage.Off;
            draw.reflectionProbeUsage=ReflectionProbeUsage.Off;
            draw.enabled=false;
            stream=new Point[capacity*4];
            mesh.SetVertexBufferParams(stream.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position),
                new VertexAttributeDescriptor(VertexAttribute.Normal),
                new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,4));
            var indices=new ushort[capacity*6];
            for(int i=0;i<capacity;i++)
            {
                int v=4*i, k=6*i;
                indices[k]=(ushort)v; indices[k+1]=(ushort)(v+2); indices[k+2]=(ushort)(v+1);
                indices[k+3]=(ushort)v; indices[k+4]=(ushort)(v+3); indices[k+5]=(ushort)(v+2);
            }
            mesh.SetIndexBufferParams(indices.Length,IndexFormat.UInt16);
            mesh.SetIndexBufferData(indices,0,0,indices.Length,NoScan);
            mesh.subMeshCount=1;
            mesh.bounds=World;
        }

        public void Begin() => count=0;
        public void Hide()
        {
            count=0;
            if(draw && draw.enabled)draw.enabled=false;
        }

        public void Submit()
        {
            if(count==0){Hide();return;}
            mesh.SetVertexBufferData(stream,0,0,count,0,NoScan);
            var part=new SubMeshDescriptor(0,3*(count/2))
                { bounds=World,vertexCount=count,firstVertex=0 };
            mesh.SetSubMesh(0,part,NoScan);
            if(!draw.enabled)draw.enabled=true;
        }

        static Color32 Pigment(float opacity, uint tint)
            =>new Color32((byte)(tint>>16),(byte)(tint>>8),(byte)tint,(byte)Mathf.Clamp(opacity*255+.5f,0,255));
        void Put(Vector3 p, Vector3 n, Color32 c, Vector4 stage, float x,float y)
        {
            stream[count++]=new Point{p=p,normal=n,color=c,stage=stage,uv=new Vector2(x,y)};
        }

        // x and y span the full U and V extents. A negative span mirrors the art.
        internal void Paint(int tile, Vector3 center, Vector3 x, Vector3 y, float opacity,
            float age=0, float erosion=0, float wind=0, uint tint=0xffffff)
        {
            if(opacity<.004f || erosion>=1 || count>=stream.Length)return;
            var stage=new Vector4(tile,age,erosion,wind);
            var c=Pigment(opacity,tint);
            x*=.5f; y*=.5f;
            Put(center-x-y,default,c,stage,0,0);
            Put(center+x-y,default,c,stage,1,0);
            Put(center+x+y,default,c,stage,1,1);
            Put(center-x+y,default,c,stage,0,1);
        }

        internal void Section(int tile,Vector3 a,Vector3 b,Vector3 sideA,Vector3 sideB,
            float u,float v,float alphaA,float alphaB,float phase,float warp)
        {
            if(count>=stream.Length || Mathf.Max(alphaA,alphaB)<.004f)return;
            var stage=new Vector4(tile,phase,0,warp);
            var c=Pigment(alphaA,0xffffff);var d=Pigment(alphaB,0xffffff);
            Put(a-sideA,default,c,stage,u,0);
            Put(b-sideB,default,d,stage,v,0);
            Put(b+sideB,default,d,stage,v,1);
            Put(a+sideA,default,c,stage,u,1);
        }

        internal void Facet(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 left,Vector3 right,
            float opacity,float phase,float erosion)
        {
            if(opacity<.004f || erosion>=1 || count>=stream.Length)return;
            var stage=new Vector4(56,phase,erosion,0);
            var ink=Pigment(opacity,0xffffff);
            Put(a,left,ink,stage,0,0);Put(b,right,ink,stage,1,0);
            Put(c,right,ink,stage,1,1);Put(d,left,ink,stage,0,1);
        }

        public void Dispose()
        {
            if(draw)draw.enabled=false;
            Battlefield.DestroyOwned(mesh);
            Battlefield.DestroyOwned(root);
        }
    }
}
