using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    // Eight colour ramps in one linear, premultiplied texture. The mesh uses
    // the existing atlas pass and depth order below character sprites.
    internal sealed class CalcificationField : IDisposable
    {
        const int N=120;
        const int Ivory=0, Gold=1, Amber=2, Teal=3, Red=4, Burgundy=5, Mist=6, Green=7;
        readonly List<Vector3> vertices=new List<Vector3>(8800);
        readonly List<Vector2> uv=new List<Vector2>(8800);
        readonly List<int> indices=new List<int>(14000);
        readonly Vector3[] unit=new Vector3[N+1];
        readonly float[] lift=new float[N+1];
        readonly Mesh mesh=new Mesh { name="Calcification • calcium lattice" };
        readonly Texture2D tint;
        Vector3 center;
        float radius, previousRadius, lastClock=-1;
        bool hostile, lastHostile, lastLow;
        const float Tau=2*Mathf.PI;

        readonly FortressBoc boc=new FortressBoc();
        public CalcificationField()
        {
            mesh.MarkDynamic();
            for(int i=0;i<N;i++)
            {
                float a=Tau*i/N;
                unit[i]=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            }
            unit[N]=unit[0];
            tint=new Texture2D(128,8,TextureFormat.RGBA32,false,true) {
                name="Calcification • light ramps",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
            };
            var pigments=new [] {
                new Color(1f,.969f,.788f), new Color(1f,.711f,.247f),
                new Color(.80f,.285f,.048f),new Color(.11f,.84f,.943f),
                new Color(1f,.148f,.082f),new Color(.26f,.038f,.031f),
                new Color(.073f,.122f,.121f),new Color(.43f,1f,.735f)
            };
            var px=new Color32[128*8];
            for(int j=0;j<pigments.Length;j++)
                for(int i=0;i<128;i++)px[j*128+i]=pigments[j]*(i/127f);
            tint.SetPixels32(px);
            tint.Apply(false,true);
        }

        void V(Vector3 p,int band,float a)
        {
            vertices.Add(p);
            uv.Add(new Vector2((.5f+127*Mathf.Clamp01(a))/128,(band+.5f)/8));
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int pigment,float x,float y,float z,float w)
        {
            int i=vertices.Count;
            V(a,pigment,x);V(b,pigment,y);V(c,pigment,z);V(d,pigment,w);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }
        void Face(Vector3 a,Vector3 b,Vector3 c,int band,float x,float y,float z)
        {
            int i=vertices.Count;
            V(a,band,x);V(b,band,y);V(c,band,z);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
        }
        Vector3 P(int i,float r)
        {
            return unit[i]*r+Vector3.up*(.19f+lift[i]*(r/radius));
        }
        void Edge(int i,float inner,float outer,int band,float a,float b)
        {
            Quad(P(i,inner),P(i+1,inner),P(i+1,outer),P(i,outer),band,a,a,b,b);
        }
        void Bar(Vector3 mid,Vector3 axis,Vector3 side,int band,float strength)
        {
            Quad(mid-axis-side,mid+axis-side,mid+axis+side,mid-axis+side,
                 band,strength,strength,strength,strength);
        }
        void Prism(Vector3 p,Vector3 radial,Vector3 tangent,float size,float alpha)
        {
            // Triangular facets with an offset crown, darker down the outside.
            var foot=p-radial*(size*.14f);
            var top=p+Vector3.up*(size*1.38f)+radial*(size*.26f);
            var left=p-tangent*(size*.34f)+Vector3.up*(size*.46f);
            var right=left+tangent*(size*.68f);
            var seam=p-radial*(size*.25f)+Vector3.up*(size*.67f);
            Face(left,top,seam,Ivory,.74f*alpha,alpha,.54f*alpha);
            Face(seam,top,right,hostile?Red:Gold,.98f*alpha,.6f*alpha,.3f*alpha);
            Face(left,seam,foot,Gold,.38f*alpha,.91f*alpha,.06f*alpha);
            Face(seam,right,foot,hostile?Burgundy:Amber,.77f*alpha,.34f*alpha,.12f*alpha);
            var glint=tangent*(size*.024f);
            Quad(top,seam+glint,foot,seam-glint,Ivory,0,.73f*alpha,0,.28f*alpha);
        }
        void Etch(int i,float amount)
        {
            var n=unit[i];var side=new Vector3(-n.z,0,n.x);
            var e=P(i,radius-.81f);
            float s=i%30==0?1:.66f;
            int t=hostile?Red:Gold;
            // A stepped medical seal echoes the corners of the cast atlas.
            var cross=e-n*(s*.12f);
            var x=side*(s*.46f);var y=n*(s*.46f);
            Bar(cross,x,y*.31f,t,amount);
            Bar(cross,x*.31f,y,t,amount);
            Bar(cross,x*.88f,y*.16f,Ivory,amount);
            Bar(cross,x*.16f,y*.88f,Ivory,amount);
            for(int sign=-1;sign<=1;sign+=2)
            {
                var d=side*sign;
                var start=e+d*(.62f*s);
                Bar(start+n*(.09f*s),n*(.20f*s),d*.035f,Ivory,.87f*amount);
                Bar(start+n*(.29f*s)+d*(.24f*s),n*.032f,d*(.26f*s),t,.75f*amount);
                Bar(start+n*(.4f*s)+d*(.48f*s),n*(.14f*s),d*.031f,t,.8f*amount);
            }
        }
        void Rebuild(Vector3 at,float r,float time,Func<float,float,float> ground,
                     bool enemy,bool low,Unit[] visible,string ownerTeam)
        {
            bool sample=previousRadius!=r || (at-center).sqrMagnitude>.0001f;
            center=at;radius=r;hostile=enemy;
            if(sample)
            {
                for(int i=0;i<N;i++)lift[i]=ground(at.x+unit[i].x*r,at.z+unit[i].z*r)-at.y;
                lift[N]=lift[0];
            }
            vertices.Clear();uv.Clear();indices.Clear();
            int rim=enemy?Red:Amber,marker=enemy?Red:Teal;
            float light=.5f+.5f*Mathf.Cos(Tau*time);
            float rise=.25f+.75f*Mathf.SmoothStep(0,1,time/.60f);
            float tail=Mathf.Clamp01((10-time)/.65f);
            float strength=rise*tail;
            float phase=Mathf.Repeat(time*.5f,1);
            float ring=r*(.22f+.74f*phase);
            float ringLight=.62f*strength*Mathf.Sin(Mathf.PI*phase);
            int sweep=Mathf.FloorToInt(Mathf.Repeat(time*.16f,1)*N);
            for(int i=0;i<N;i++)
            {
                int j=(N+i-sweep)%40;
                float beam=Mathf.Max(0,1-j/8f);
                // The solid hairline never breathes or expands past the hit radius.
                Edge(i,r-1.45f,r-.20f,rim,0,(.13f+.10f*light+.21f*beam)*rise);
                Edge(i,r-.20f,r-.09f,rim,.85f,.95f);
                Edge(i,r-.09f,r,Ivory,.97f,.14f);
                Edge(i,r-.37f,r-.25f,marker,.24f,.72f);
                if(j<7)Edge(i,r-.60f,r-.20f,Ivory,.02f,beam*.86f*strength);
                if(i%15>1 && i%15<13)
                {
                    Edge(i,r-1.35f,r-1.28f,Gold,.2f*rise,.74f*rise);
                    if(!low && i%3==0)Edge(i,r-1.27f,r-1.04f,Ivory,.6f*strength,.04f);
                }
                // The inner gauge recedes over ten seconds. Keep the outer hit boundary stable.
                int clock=(N+N/4-i-1)%N;
                float left=N*(1-time*.1f)-clock;
                if(left>0)Edge(i,r-1.64f,r-1.5f,marker,.32f*rise,.92f*rise);
                if(left>0 && left<=1)Edge(i,r-1.81f,r-1.43f,Ivory,1,1);
                if(low || boc.Ready)continue;
                Edge(i,r*.44f,r-1.3f,enemy?Burgundy:Mist,0,.17f*strength);
                Edge(i,ring-1.55f,ring,Gold,0,.19f*ringLight);
                if((i+sweep)%12<10)Edge(i,ring-.11f,ring,Ivory,.12f*ringLight,ringLight);
            }
            for(int i=0;i<N;i+=boc.Ready?30:15)Etch(i,(boc.Ready?.66f:.86f)*rise);
            if(!boc.Ready)for(int i=0;i<N;i+=low?15:5)
            {
                var n=unit[i];var right=new Vector3(-n.z,0,n.x);
                float t=Mathf.Repeat(time*.59f+i*.137f,1);
                float a=Mathf.Sin(Mathf.PI*t)*strength;
                bool major=i%15==0;
                var p=P(i,r-(major?1.99f:1.04f))+Vector3.up*(.12f+.61f*t);
                Prism(p,n,right,major?1.31f:.50f+.23f*light,major?(.74f+.26f*a)*strength:.85f*a);
                if(!low)
                {
                    var spark=P(i,r*(.48f+.34f*t))+right*.52f+Vector3.up*(.12f+1.76f*t);
                    var dx=right*(.073f+.05f*t);
                    var dy=Vector3.up*(.18f+.18f*t);
                    Quad(spark-dx,spark+dy,spark+dx,spark-dy,Ivory,.26f*a,a,.64f*a,.1f*a);
                }
            }
            // Only use the same visible snapshot as the caster. No roster lookup.
            if(!low && visible!=null)
            {
                float t=Mathf.Repeat(time,1);
                float a=strength*Mathf.Sin(Mathf.PI*t)*.85f;
                foreach(var u in visible)
                {
                    if(u==null || !u.alive || u.kind!="hero" || u.team!=ownerTeam || u.hp>=u.maxHp)continue;
                    float dx=u.x-at.x,dz=u.z-at.z;
                    if(dx*dx+dz*dz>r*r)continue;
                    var pt=new Vector3(dx,ground(u.x,u.z)-at.y+.36f+t*2.45f,dz);
                    // Two short lights lift on each healing beat at ankle height.
                    for(int j=-1;j<=1;j+=2)
                    {
                        var m=pt+new Vector3(j*(1.42f-.26f*t),j*.21f,.23f*j);
                        var along=new Vector3(0,.26f,0);var across=new Vector3(.25f,0,.09f);
                        Bar(m,along,across*.27f,Green,a);
                        Bar(m,along*.27f,across,Green,a);
                    }
                }
            }
            mesh.Clear(false);
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0,true);
            previousRadius=r;lastClock=time;lastHostile=enemy;lastLow=low;
        }
        public void Draw(BattleEffectPool pool,Camera camera,Vector3 at,float r,float age,Func<float,float,float> height,
                         string casterTeam,string viewTeam,Unit[] visible,bool low)
        {
            bool enemy=(casterTeam=="A" || casterTeam=="E") && casterTeam!=viewTeam;
            if(previousRadius!=r || (at-center).sqrMagnitude>r*r*.03f || age<lastClock ||
               age-lastClock>=1f/(low?24:48) || enemy!=lastHostile || low!=lastLow)
                Rebuild(at,r,age,height,enemy,low,visible,casterTeam);
            boc.Draw(pool,camera,at,r,age,height,visible,casterTeam,low);
            pool.Draw(at,Quaternion.identity,Vector2.one,new Vector4(-2,0,1,1),
                      Color.white,tint,mesh:mesh,fixedOrder:-17600);
        }
        public void Dispose()
        {
            boc.Dispose();Battlefield.DestroyOwned(mesh);Battlefield.DestroyOwned(tint);
        }
    }
}
