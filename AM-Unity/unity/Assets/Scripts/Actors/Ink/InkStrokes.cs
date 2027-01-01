#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    // Camera-plane facets and terrain-following ribbons share the regular sprite pass.
    // Each row is one hue. U interpolates opacity, avoiding a renderer per fleck.
    internal enum Ink124
    {
        Void, Shadow, Plum, Violet, Iris, Lilac, Rose, Pearl, Ice, Sky, Sea, Aqua,
        Star, Ochre, Gold, Ash, Red, Ember, Coral, Cyan, Ink, Azure, Night, Glint,
        Basalt, Slate, Sand, Clay, Magma, PlumPink, Azalea, Petal, Bolt
    }

    internal sealed class Strokes124 : IDisposable
    {
        readonly Mesh mesh;
        readonly List<Vector3> vertices=new List<Vector3>(4096);
        readonly List<Vector2> uv=new List<Vector2>(4096);
        readonly List<int> triangles=new List<int>(6144);
        const int Samples=32;
        static readonly uint[] hues={
            0x100b26,0x211354,0x471289,0x7919ff,0x9249ff,0xbc8fff,0xe6adff,0xfff5ff,
            0xd3faff,0x6edfff,0x148bcd,0x23efef,0xfffffc,0xffb452,0xffe6a2,0x9cb6d9,
            0x8d1837,0xff4337,0xff9980,0x32dcff,0x0c193e,0x345aff,0x201c5d,0xff65f3,
            0x201c23,0x514452,0xffe2ac,0x95614d,0xff642a,0x5f175b,0xff4d9b,0xffbfde,0x7a68ff
        };
        public static Texture2D Palette()
        {
            var tex=new Texture2D(Samples,hues.Length,TextureFormat.RGBA32,false)
            {name="Battle ink ramp",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[Samples*hues.Length];
            for(int row=0;row<hues.Length;row++)
            {
                uint c=hues[row];
                for(int j=0;j<Samples;j++)
                    pixels[row*Samples+j]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,(byte)(j*255/(Samples-1)));
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);
            return tex;
        }

        public Strokes124(string name)
        {
            mesh=new Mesh{name=name};
            mesh.MarkDynamic();
        }
        public void Clear(){vertices.Clear();uv.Clear();triangles.Clear();}
        public void Dispose()=>Battlefield.DestroyOwned(mesh);
        public void Submit(BattleEffectPool pool,Texture2D palette,int order)
        {
            if(vertices.Count==0)return;
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0,true);
            pool.Draw(Vector3.zero,Quaternion.identity,Vector2.one,new Vector4(21,0,0,0),Color.white,palette,mesh,order);
        }
        void Add(Vector3 p,Ink124 c,float a)
        {
            vertices.Add(p);
            uv.Add(new Vector2((.5f+Mathf.Clamp01(a)*(Samples-1))/Samples,((int)c+.5f)/hues.Length));
        }
        // Keep 16-bit indices. At saturation skip ornament, never corrupt another skill.
        const int Limit=64000;
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Ink124 color,float alpha=1,float end=-1)
        {
            int k=vertices.Count;if(k>=Limit)return;
            Add(a,color,alpha);Add(b,color,end<0?alpha:end);Add(c,color,alpha);
            triangles.Add(k);triangles.Add(k+1);triangles.Add(k+2);
        }
        public void Face(Vector3 p,Vector3 q,Vector3 r,Vector3 s,Ink124 color,float a=1,float b=1)
        {
            int k=vertices.Count;if(k>=Limit)return;
            Add(p,color,a);Add(q,color,a);Add(r,color,b);Add(s,color,b);
            triangles.Add(k);triangles.Add(k+1);triangles.Add(k+2);
            triangles.Add(k);triangles.Add(k+2);triangles.Add(k+3);
        }
        public void Band(Vector3 a,Vector3 b,Vector3 cross,Ink124 c,float opacity=1,float tip=-1)
        {
            var v=cross*.5f; Face(a-v,a+v,b+v,b-v,c,opacity,tip<0?opacity:tip);
        }
        public void Light(Vector3 a,Vector3 b,Vector3 spread,Ink124 color,float strength)
        {
            Face(a,b,b+spread,a+spread,color,strength,0);
            Face(a,b,b-spread,a-spread,color,strength,0);
        }
        public void Gem(Vector3 p,Vector3 axis,Vector3 width,Ink124 color,float opacity=1)
            =>Face(p-axis,p+width,p+axis,p-width,color,opacity,opacity);
        public void Star(Vector3 p,Vector3 x,Vector3 y,Ink124 c,float opacity)
        {
            Gem(p,x,y*.105f,c,opacity);Gem(p,y,x*.105f,c,opacity);
        }
        public void Soft(Vector3 p,Vector3 x,Vector3 y,Ink124 c,float opacity,int count=12)
        {
            Vector3 prior=p+x;
            for(int j=1;j<=count;j++)
            {
                float a=2*Mathf.PI*j/count;
                var next=p+x*Mathf.Cos(a)+y*Mathf.Sin(a);
                Tri(prior,p,next,c,0,opacity);
                prior=next;
            }
        }
        public void Arc(Vector3 p,Vector3 x,Vector3 y,float radius,float width,float a,float sweep,Ink124 c,float opacity,int count=28)
        {
            var first=x*Mathf.Cos(a)+y*Mathf.Sin(a);
            for(int j=1;j<=count;j++)
            {
                float t=a+sweep*j/count;
                var next=x*Mathf.Cos(t)+y*Mathf.Sin(t);
                Face(p+first*radius,p+first*(radius-width),p+next*(radius-width),p+next*radius,c,opacity,opacity);
                first=next;
            }
        }
    }
}
#endif
