using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshLan
{
    // Receipts are already seat-filtered. Terrain, camera and the public cast
    // are the only inputs to placement. Never resolve a victim or a roster row.
    internal sealed partial class BrushImpact : IDisposable
    {
        const float Lifetime=.65f;
        readonly Transform parent;
        readonly Camera camera;
        readonly Func<float,float,float> height;
        readonly Brush[] beds;
        readonly Pulse[] pool=new Pulse[4];
        readonly Material material;
        int cursor,lastSeq;
        string seat;

        internal BrushImpact(Transform parent,Camera camera,Func<float,float,float> height,Brush[] beds)
        {
            this.parent=parent;this.camera=camera;this.height=height;
            this.beds=beds??Array.Empty<Brush>();
            var shader=Resources.Load<Shader>("SkillFX/BrushPulse");
            if(shader)material=new Material(shader){name="Brush / kinetic paint"};
        }

        internal static bool Fresh(BrushHit hit,Snapshot view)
        {
            float dt=view.time-hit.time;
            return hit.seq>0 && dt>=-.003f && dt<=.38f && string.IsNullOrEmpty(view.winner);
        }

        internal void Sync(Snapshot view,string self)
        {
            if(seat!=self){Reset();seat=self;}
            if(!material || view.brushHits==null || string.IsNullOrEmpty(self))return;
            foreach(var hit in view.brushHits)
            {
                if(hit==null || hit.seq<=lastSeq)continue;
                lastSeq=hit.seq;
                if(!Fresh(hit,view))continue;
                var pulse=pool[cursor]??(pool[cursor]=new Pulse(parent,material));
                cursor=(cursor+1)%pool.Length;
                var at=new Vector3(hit.x,0,hit.z);
                Brush bed=null;
                if(hit.located && Mathf.Abs(hit.x)<512 && Mathf.Abs(hit.z)<512)
                    foreach(var b in beds)
                        if(b!=null && Battlefield.InsideBrush(b,hit.x,hit.z)){bed=b;break;}
                if(bed!=null)at.y=height(at.x,at.z);
                var dir=new Vector2(hit.dx,hit.dz);
                if(!(dir.sqrMagnitude>.0001f && dir.sqrMagnitude<1e6f))dir=Vector2.right;
                string hero=null;
                foreach(var owner in view.roster??Array.Empty<Unit>())
                    if(owner?.id==self){hero=owner.hero;break;}
                pulse.Begin(hit,bed,at,dir.normalized,view.time,height,camera,hero);
            }
        }

        internal void Animate(float now)
        {
            for(int i=0;i<pool.Length;i++)if(pool[i]!=null && pool[i].active)pool[i].Draw(now,camera);
        }
        internal void Reset()
        {
            cursor=lastSeq=0;
            foreach(var p in pool)p?.Stop();
        }
        public void Dispose()
        {
            foreach(var p in pool)p?.Dispose();
            Battlefield.DestroyOwned(material);
        }

        // One persistent draw for rooted blades and one for transient paint
        // and airborne geometry. No particle GameObjects or per-frame materials.
        internal sealed class Sheet : IDisposable
        {
            readonly GameObject root;
            readonly Mesh mesh;
            readonly MeshRenderer renderer;
            readonly List<Vector3> vertices=new List<Vector3>(1024);
            readonly List<Vector4> uv=new List<Vector4>(1024);
            readonly List<Vector4> roots=new List<Vector4>(1024);
            readonly List<Color32> colors=new List<Color32>(1024);
            readonly List<int> indices=new List<int>(3072);
            internal Sheet(Transform parent, Material mat,string label,int order)
            {
                root=new GameObject(label);
                root.transform.SetParent(parent,false);
                mesh=new Mesh{name=label};mesh.MarkDynamic();
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                renderer=root.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                renderer.sharedMaterial=mat;
                renderer.sortingOrder=order;
                renderer.enabled=false;
            }
            internal void Start(Vector3 at)
            {
                root.transform.position=at;
                vertices.Clear();uv.Clear();roots.Clear();colors.Clear();indices.Clear();
            }
            internal int V(Vector3 p,Color c,float u,float v,float mode,float k=0,Vector4 custom=default)
            {
                int i=vertices.Count;
                vertices.Add(p);uv.Add(new Vector4(u,v,mode,k));colors.Add(c);
                if(mode==5)roots.Add(custom);
                return i;
            }
            internal void Link(int p)
            {
                indices.Add(p-2);indices.Add(p-1);indices.Add(p);
                indices.Add(p);indices.Add(p-1);indices.Add(p+1);
            }
            internal void Commit()
            {
                renderer.enabled=indices.Count>0;
                if(!renderer.enabled)return;
                mesh.Clear(false);
                mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uv);
                if(roots.Count!=0)mesh.SetUVs(1,roots);
                mesh.SetTriangles(indices,0,false);
                mesh.bounds=new Bounds(Vector3.zero,new Vector3(36,28,36));
            }
            internal void Apply(MaterialPropertyBlock b)=>renderer.SetPropertyBlock(b);
            internal void Hide()=>renderer.enabled=false;
            public void Dispose(){Battlefield.DestroyOwned(mesh);Battlefield.DestroyOwned(root);}
        }

        enum Form { Slash,Heavy,Shot,Arts,Fire,Lightning,Frost }
        sealed partial class Pulse : IDisposable
        {
            static readonly int Beat=Shader.PropertyToID("_Pulse"),Axis=Shader.PropertyToID("_Axis");
            readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
            readonly Sheet plants,paint;
            internal bool active;
            bool local,area;
            Vector3 center,forward,right,up,cross;
            Vector2 axis;
            float born,scale;
            Form form;
            Color tone,shade,hot;
            int seed,tufts;
            readonly Vector3[] anchors=new Vector3[34];
            // Deterministic visual noise, independent of combat RNG and of every target.
            float R(int i)=>Mathf.Repeat(Mathf.Sin(seed+i*91.753f)*1357.917f,1);
            static Color C(uint c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
            static Color A(Color c,float alpha){c.a=Mathf.Clamp01(alpha);return c;}
            public Pulse(Transform parent,Material mat)
            {
                plants=new Sheet(parent,mat,"Brush / local bend",3300);
                paint=new Sheet(parent,mat,"Brush / cut and debris",BattleEffectPool.ImpactOrder+3);
            }

            internal void Begin(BrushHit h, Brush bed,Vector3 at,Vector2 dir,float now,Func<float,float,float> height,Camera cam,string hero)
            {
                Stop();
                seed=17+(h.seq%61)*103;
                active=true;born=now;center=at;axis=dir;area=h.area;
                local=bed==null;
                switch(h.kind)
                {
                    case "slash":form=Form.Slash;tone=C(0xff9952);shade=C(0x561327);break;
                    case "heavy":form=Form.Heavy;tone=C(0xffc16a);shade=C(0x482131);break;
                    case "shot":form=Form.Shot;tone=C(0xffd764);shade=C(0x472335);break;
                    case "fire":form=Form.Fire;tone=C(0xff621d);shade=C(0x971331);break;
                    case "lightning":form=Form.Lightning;tone=C(0x53dfff);shade=C(0x4936b3);break;
                    case "frost":form=Form.Frost;tone=C(0x90ebff);shade=C(0x224996);break;
                    default:form=Form.Arts;tone=C(0xd198ff);shade=C(0x532090);break;
                }
                // Pigment is taken from the local operator, never the hit unit.
                switch(hero)
                {
                    case "typhon":tone=C(0xd184ff);shade=C(0x3c199b);break;
                    case "ulpian":tone=C(0x77d5ff);shade=C(0x183373);break;
                    case "chen":tone=C(0xff5030);shade=C(0x7f1030);break;
                    case "dusk":tone=C(0x51f1d7);shade=C(0x134346);break;
                    case "duke234":tone=C(0xff484d);shade=C(0x65072b);break;
                    case "ines":tone=C(0xff9d5d);shade=C(0x8d242e);break;
                    case "saria":tone=C(0x79e7dc);shade=C(0x326d69);break;
                    case "gdglow":tone=C(0xef91ff);shade=C(0x6523a4);break;
                }
                hot=Color.Lerp(tone,Color.white,.78f);
                scale=area?1.29f:form==Form.Heavy?1.26f:1.17f;
                if(local)return;
                plants.Start(at);
                tufts=0;
                // Jittered sampling only inside the public brush polygon.
                for(int i=0;i<485;i++)
                {
                    float a=i*2.399963f;
                    float len=Mathf.Sqrt((i+.5f)/485)*4.8f*scale;
                    float x=len*Mathf.Cos(a)+.18f*(R(i)-.5f);
                    float z=len*Mathf.Sin(a)+.18f*(R(600+i)-.5f);
                    if(!Battlefield.InsideBrush(bed,at.x+x,at.z+z))continue;
                    float ground=height(at.x+x,at.z+z)-at.y;
                    var root=new Vector3(x,ground+.56f,z);
                    if(i%10==0 && len<4.2f*scale && tufts<anchors.Length)
                        anchors[tufts++]=root-Vector3.up*.37f;
                    float angle=a+R(1100+i)*3.7f;
                    var lean=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    float phase=R(2200+i)*6.28f;
                    var across=(lean*.47f+cam.transform.right*.75f).normalized;
                    float high=1.47f+1.14f*R(3100+i),w=.119f+.15f*R(4100+i);
                    Color tip=Color.Lerp(C(0x588466),C(0xc4d982),R(5300+i));
                    for(int j=0;j<=4;j++)
                    {
                        float v=j*.25f;
                        var mid=root+Vector3.up*(high*v)+lean*(v*v*(.31f+.71f*R(6100+i)));
                        var edge=across*(w*(1-.98f*v*v));
                        var data=new Vector4(x,z,v,phase);
                        var col=Color.Lerp(C(0x11332e),tip,v);
                        int p=plants.V(mid-edge,col,-1,v,5,phase,data);
                        plants.V(mid+edge,col,1,v,5,phase,data);
                        if(j>0)plants.Link(p);
                    }
                }
                plants.Commit();
                props.SetVector(Axis,new Vector4(dir.x,dir.y,0,0));
            }

            internal void Draw(float now,Camera cam)
            {
                float age=Mathf.Max(0,now-born);
                if(age>=(local?.255f:Lifetime)){Stop();return;}
                var tr=cam.transform;
                right=tr.right;up=tr.up;
                if(local)
                {
                    // The same short brush cut at a fixed point below the reticle.
                    // Do not suggest a direction when the simulation withheld one.
                    float depth=cam.orthographic?12f:Mathf.Max(2,cam.nearClipPlane+1);
                    paint.Start(cam.ViewportToWorldPoint(new Vector3(.5f,.274f,depth)));
                    forward=right;cross=up;
                    float unit=(cam.orthographic?cam.orthographicSize:depth*Mathf.Tan(cam.fieldOfView*.008726646f))*.092f;
                    LocalFlash(age,unit);paint.Commit();return;
                }
                props.SetVector(Beat,new Vector4(age,(float)form,area?1:0,scale));
                plants.Apply(props);
                forward=Vector3.ProjectOnPlane(new Vector3(axis.x,0,axis.y),tr.forward).normalized;
                cross=Vector3.Cross(tr.forward,forward).normalized;
                paint.Start(center+Vector3.up*1.21f);
                Paint(age);
                paint.Commit();
            }
            public void Stop(){active=false;paint.Hide();plants.Hide();}
            public void Dispose(){paint.Dispose();plants.Dispose();}
        }
    }
}
