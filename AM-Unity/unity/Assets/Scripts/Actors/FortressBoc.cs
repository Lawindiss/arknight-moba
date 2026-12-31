using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    // BOC#1: range, self and buff from the supplied demkni Skill 03 set.
    // Keep source PNGs intact. Rebuild the masks once for our atlas shader.
    internal sealed class FortressBoc : IDisposable
    {
        const float Tau=2*Mathf.PI;
        static readonly Vector4 Sprite=new Vector4(21,0,0,0);
        sealed class Layer
        {
            public readonly Mesh mesh=new Mesh {name="BOC / Skill 03"};
            public readonly Vector3[] raw,points;
            public readonly Vector2[] st,uv;
            public Layer(BinaryReader f)
            {
                int n=f.ReadInt32(),m=f.ReadInt32();
                if(n<3 || n>512 || m<3 || m>3200 || m%3!=0)throw new InvalidDataException();
                raw=new Vector3[n];points=new Vector3[n];st=new Vector2[n];uv=new Vector2[n];
                for(int i=0;i<n;i++)
                {
                    raw[i]=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
                    st[i]=new Vector2(f.ReadSingle(),f.ReadSingle());
                }
                var indices=new int[m];
                for(int i=0;i<m;i++)indices[i]=f.ReadUInt16();
                mesh.MarkDynamic();mesh.vertices=raw;mesh.uv=st;mesh.triangles=indices;
            }
            public void Submit(){mesh.vertices=points;mesh.uv=uv;mesh.RecalculateBounds();}
        }
        struct Particle
        {
            public float lifetime,size,rate;
            public int columns,rows;
            public Particle(BinaryReader b)
            {
                lifetime=b.ReadSingle();size=b.ReadSingle();rate=b.ReadSingle();
                columns=b.ReadInt32();rows=b.ReadInt32();
            }
        }
        // Batch all sprites using the same atlas, independent of target count.
        sealed class Batch
        {
            readonly Mesh mesh=new Mesh{name="BOC / fragments"};
            readonly List<Vector3> pos=new List<Vector3>(160);
            readonly List<Vector2> coords=new List<Vector2>(160);
            readonly List<int> triangles=new List<int>(240);
            public Batch(){mesh.MarkDynamic();}
            public void Reset(){pos.Clear();coords.Clear();triangles.Clear();}
            public void Put(Vector3 p,Vector3 dx,Vector3 dy,Particle part,int frame)
            {
                int i=pos.Count;
                float u=1f/part.columns,v=1f/part.rows;
                float x=(frame%part.columns)*u,y=1-(1+frame/part.columns%part.rows)*v;
                pos.Add(p-dx-dy);pos.Add(p+dx-dy);pos.Add(p+dx+dy);pos.Add(p-dx+dy);
                const float pad=.002f;
                coords.Add(new Vector2(x+pad,y+pad));coords.Add(new Vector2(x+u-pad,y+pad));
                coords.Add(new Vector2(x+u-pad,y+v-pad));coords.Add(new Vector2(x+pad,y+v-pad));
                triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
                triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);
            }
            public void Bake()
            {
                mesh.Clear(false);
                if(pos.Count==0)return;
                mesh.SetVertices(pos);mesh.SetUVs(0,coords);mesh.SetTriangles(triangles,0,true);
            }
            public void Draw(BattleEffectPool pool,Vector3 at,Texture2D tex,Color color,int order)
            {
                if(pos.Count>0)pool.Draw(at,Quaternion.identity,Vector2.one,Sprite,color,tex,mesh,order);
            }
            public void Clear(){Battlefield.DestroyOwned(mesh);}
        }
        readonly Texture2D[] tex=new Texture2D[16];
        readonly Particle[] emit=new Particle[8];
        readonly Layer[] layers=new Layer[4];
        readonly Color[] ink=new Color[4];
        readonly Vector2[] tiling=new Vector2[4];
        readonly Batch[] batches=new Batch[6];
        bool ready;
        float lastTime=-1;
        Vector3 lastAt,lastForward;
        bool lastLow;
        public bool Ready=>ready;
        public FortressBoc()
        {
            try
            {
                using(var f=new BinaryReader(File.OpenRead(Path.Combine(Application.streamingAssetsPath,"SariaFortress.bytes"))))
                {
                    if(f.ReadUInt32()!=0x53415231 || f.ReadInt32()!=16 || f.ReadInt32()!=4)
                        throw new InvalidDataException();
                    for(int j=0;j<tex.Length;j++)
                    {
                        int size=f.ReadInt32();
                        if(size<32 || size>1048576)throw new InvalidDataException();
                        var t=tex[j]=new Texture2D(2,2,TextureFormat.RGBA32,false,false);
                        t.name="Saria BOC#1 / "+j;
                        if(!t.LoadImage(f.ReadBytes(size),j<7 || j>13))throw new InvalidDataException();
                        t.wrapMode=TextureWrapMode.Clamp;
                        if(j==9 || j==7 || j==10)t.wrapModeU=TextureWrapMode.Repeat;
                        t.filterMode=FilterMode.Bilinear;
                    }
                    for(int j=0;j<4;j++)layers[j]=new Layer(f);
                    for(int j=0;j<8;j++)emit[j]=new Particle(f);
                    for(int j=0;j<4;j++)
                    {
                        ink[j]=new Color(f.ReadSingle(),f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
                        tiling[j]=new Vector2(f.ReadSingle(),f.ReadSingle());
                    }
                }
                // flow_34 x mask_35; water_05; smoke_31 x water_20 x mask_23;
                // smoke_33 is the moving pattern under the calcium shell.
                Mask(7,8);Mask(9,-1);Mask(10,11);Mask(13,-1);
                foreach(int j in new[]{8,11,12}){Battlefield.DestroyOwned(tex[j]);tex[j]=null;}
                for(int j=0;j<batches.Length;j++)batches[j]=new Batch();
                ready=true;
            }
            catch(Exception e){Debug.LogWarning("Saria / BOC#1 using boundary only: "+e.Message);}
        }
        void Mask(int src,int mask)
        {
            var t=tex[src];int w=t.width,h=t.height;
            Color32[] p=t.GetPixels32(),a=mask<0?null:tex[mask].GetPixels32();
            Color32[] maskY=src==10?tex[12].GetPixels32():null;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                int k=y*w+x;
                float q=src==10?p[k].r:p[k].a;
                if(mask==8)q*=a[y*tex[8].height/h*tex[8].width+x*tex[8].width/w].a/255f;
                if(src==10)q*=(.4f+a[y*tex[11].height/h*tex[11].width+x*tex[11].width/w].r/255f)*maskY[y*tex[12].height/h*tex[12].width].r/255f;
                if(src==9 || src==10)q*=Mathf.Clamp01(4*(1-y/(float)h));
                if(src==13)
                {
                    float u=x/(float)w-.5f,v=y/(float)h-.5f;
                    q*=Mathf.Clamp01(5*(.25f-u*u-v*v));
                }
                p[k]=new Color32(255,255,255,(byte)Mathf.Clamp(q,0,255));
            }
            t.SetPixels32(p);t.Apply(false,true);
        }
        // Reproject the two stepped grid walls onto this game's circular
        // battlefield. Keep the BOC mesh indices, UV seam and vertical rings.
        void Wall(int j,Vector3 at,float r,float t,Func<float,float,float> height)
        {
            var l=layers[j];int material=1-j;
            float slide=t*(j==0?.59f:-.89f);
            for(int i=0;i<l.raw.Length;i++)
            {
                var q=l.st[i];float a=Tau*q.x;
                var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(r-(j==0?.62f:.24f));
                d.y=height(d.x+at.x,d.z+at.z)-at.y+.09f+(l.raw[i].y+.127f)*(j==0?6.2f:2.3f);
                l.points[i]=d;
                l.uv[i]=new Vector2(q.x*tiling[material].x+slide,(j==0?.5f:0)+q.y*tiling[material].y);
            }
            l.Submit();
        }
        void Fill(Vector3 at,float r,float t,Vector3 right,Vector3 up,Func<float,float,float> height)
        {
            var l=layers[2];
            for(int i=0;i<l.raw.Length;i++)
            {
                var a=l.raw[i];var d=new Vector3(a.x,0,a.y)*r;
                if(d.sqrMagnitude>r*r*.94f)d=d.normalized*(r*.967f);
                d.y=height(at.x+d.x,at.z+d.z)-at.y+.06f;
                l.points[i]=d;
                l.uv[i]=l.st[i];
            }
            l.Submit();
            var baseFx=layers[3];
            for(int i=0;i<baseFx.raw.Length;i++)
            {
                var a=baseFx.raw[i];
                baseFx.points[i]=right*(a.x*3.1f)+up*(.6f+a.y*3.1f)+Vector3.up*a.z;
                baseFx.uv[i]=baseFx.st[i];
            }
            baseFx.Submit();
        }
        void Particles(Vector3 at,float r,float t,Vector3 right,Vector3 up,
                       Func<float,float,float> height,Unit[] units,string team,bool low)
        {
            foreach(var group in batches)group.Reset();
            // Keep the original 2 x 2 plates and 4 x 4 arc sequence in sync
            // across views by deriving every phase from the remaining buff time.
            for(int i=0;i<(low?4:8);i++)
            {
                var sheet=emit[3];float phase=Mathf.Repeat(t/sheet.lifetime+i*.389f,1);
                float pulse=Mathf.Sin(phase*Mathf.PI);
                float a=Tau*i/(low?4:8)+.22f+.035f*Mathf.Sin(t+i);
                var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(r-1.45f);
                d.y=height(at.x+d.x,at.z+d.z)-at.y+.30f+phase*1.82f;
                float size=sheet.size*2.68f*pulse;
                var dx=(right+up*(.29f*Mathf.Sin(4*a+t)))*size;
                var dy=(up-right*(.29f*Mathf.Sin(4*a+t)))*size;
                batches[0].Put(d,dx,dy,sheet,i%4);
                if(low)continue;
                var arc=emit[2];float burst=Mathf.Repeat(t*arc.rate+i*.419f,1)/arc.rate;
                if(burst<arc.lifetime)
                {
                    var d2=d;d2.y-=phase*1.82f-.5f;
                    batches[1].Put(d2,right*1.86f,up*1.93f,arc,(int)(16*burst/arc.lifetime));
                }
            }
            if(!low)
            {
                var chip=emit[4];
                for(int i=0;i<(int)(chip.lifetime*chip.rate);i++)
                {
                    float age=Mathf.Repeat(t/chip.lifetime+i*.273f,1);
                    float a=2.40f*i+.33f*age;
                    var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(r*(.68f+age*.20f));
                    d.y=.22f+height(at.x+d.x,at.z+d.z)-at.y+age*1.85f;
                    float q=chip.size*(.28f+.43f*Mathf.Sin(i*1.7f)*Mathf.Sin(i*1.7f))*Mathf.Sin(Mathf.PI*age);
                    batches[2].Put(d,right*q,up*q,chip,i%4);
                }
                var arc=emit[6];float flash=Mathf.Repeat(t*arc.rate,1);
                batches[1].Put(up*2.1f,right*3.35f,up*3.35f,arc,(int)(flash*16));
                var glint=emit[5];var ray=emit[7];
                for(int i=0;i<10;i++)
                {
                    float p=Mathf.Repeat(t/glint.lifetime+.31f*i,1);
                    float w=glint.size*Mathf.Sin(p*Mathf.PI)*1.2f;
                    batches[4].Put(right*Mathf.Sin(4.7f*i+p)*2.6f+up*(.8f+4.7f*p),right*w,up*w,glint,(int)(p*9));
                }
                for(int i=0;i<4;i++)
                {
                    float p=Mathf.Repeat(t/ray.lifetime+.28f*i,1);
                    float w=1.1f*Mathf.Sin(Mathf.PI*p);
                    batches[5].Put(right*((i%2==0?-1:1)*(1.7f+i*.22f))+up*(1.15f+p*2.7f),right*w,up*(w*.37f),ray,i);
                }
                if(units!=null)foreach(var u in units)
                {
                    if(u==null || !u.alive || u.kind!="hero" || u.team==team)continue;
                    float x=u.x-at.x,z=u.z-at.z;
                    if(x*x+z*z>r*r)continue;
                    var foot=new Vector3(x,height(u.x,u.z)-at.y+.21f,z);
                    var dust=emit[0];var piece=emit[1];
                    for(int i=0;i<3;i++)
                    {
                        float p=Mathf.Repeat(t/dust.lifetime+.33f*i,1);
                        float w=1.74f*Mathf.Sin(p*Mathf.PI);
                        var d=foot+right*(i-1)*1.14f+up*(.26f+p*1.43f);
                        batches[3].Put(d,right*w,up*w,dust,(int)(p*16));
                        float b=Mathf.Repeat(t/piece.lifetime+.31f*i,1);
                        float half=piece.size*1.5f*Mathf.Sin(b*Mathf.PI);
                        batches[2].Put(foot+right*(i-1)*1.5f+up*(.13f+2.4f*b),right*half,up*half,piece,i);
                    }
                }
            }
            foreach(var group in batches)group.Bake();
        }
        public void Draw(BattleEffectPool pool,Camera cam,Vector3 at,float r,float age,
                         Func<float,float,float> height,Unit[] visible,string casterTeam,bool low)
        {
            if(!ready || !cam)return;
            var ct=cam.transform;
            if(age<lastTime || age-lastTime>=(low?1f/22:1f/42) || (at-lastAt).sqrMagnitude>3f ||
               (ct.forward-lastForward).sqrMagnitude>.0004f || low!=lastLow)
            {
                Wall(0,at,r,age,height);Wall(1,at,r,age,height);
                Fill(at,r,age,ct.right,ct.up,height);
                Particles(at,r,age,ct.right,ct.up,height,visible,casterTeam,low);
                lastTime=age;lastAt=at;lastForward=ct.forward;lastLow=low;
            }
            float strength=(.25f+.75f*Mathf.SmoothStep(0,1,age/.44f))*Mathf.SmoothStep(0,1,(10-age)/.58f);
            float beat=.5f+.5f*Mathf.Cos(age*Tau);
            var rot=Quaternion.identity;
            if(!low)pool.Draw(at,rot,Vector2.one,Sprite,new Color(ink[3].r,ink[3].g,ink[3].b,.53f*strength),tex[13],layers[2].mesh,-17900);
            var fire=ink[1];fire.a*=(1.7f+.57f*beat)*strength;
            var rim=ink[0];rim.a*=2.45f*strength;
            pool.Draw(at,rot,Vector2.one,Sprite,fire,tex[9],layers[0].mesh,-17750);
            pool.Draw(at,rot,Vector2.one,Sprite,rim,tex[7],layers[1].mesh,-17740);
            if(!low)pool.Draw(at,rot,Vector2.one,Sprite,new Color(1,.45f,.14f,.59f*strength),tex[10],layers[0].mesh,-17745);
            // Keep the insignia behind the caster and all sprites under health bars.
            var p=at+ct.up*(2.57f+.18f*Mathf.Sin(age*2.7f));
            pool.Draw(at,rot,Vector2.one,Sprite,new Color(1,.81f,.59f,.86f*strength),tex[1],layers[3].mesh,-17455);
            pool.Draw(p,ct.rotation,new Vector2(6.6f,6.25f),Sprite,new Color(1,1,1,.89f*strength),tex[0],fixedOrder:-17450);
            batches[0].Draw(pool,at,tex[2],new Color(1,.94f,.87f,.95f*strength),-17470);
            if(!low)
            {
                batches[1].Draw(pool,at,tex[3],new Color(1,.74f,.29f,.9f*strength),-17440);
                batches[2].Draw(pool,at,tex[4],new Color(.92f,.75f,.62f,.92f*strength),-17462);
                batches[3].Draw(pool,at,tex[5],new Color(.62f,.39f,.23f,.55f*strength),-17468);
                batches[4].Draw(pool,at,tex[15],new Color(1,.75f,.23f,.98f*strength),-17438);
                batches[5].Draw(pool,at,tex[6],new Color(1,.71f,.19f,.76f*strength),-17435);
            }
        }
        public void Dispose()
        {
            foreach(var obj in layers)if(obj!=null)Battlefield.DestroyOwned(obj.mesh);
            foreach(var t in tex)if(t)Battlefield.DestroyOwned(t);
            foreach(var g in batches)g?.Clear();
            ready=false;
        }
    }
}
