#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        // The packaged CourtPresenter draws the main fog, E wave, column,
        // projectile and stun. These are the accompanying 2.5.4 blood strokes.
        RedDetails redDetails;
        internal int RedDetailVertices => redDetails?.Count ?? 0;

        void AddRedDetail(CombatEvent e)
        {
            switch(e.action)
            {
                case "amberBreak": case "amber": case "spawn": case "drain": case "guard":
                case "q": case "e": case "hit": break;
                default: return;
            }
            if(float.IsNaN(e.time) || float.IsInfinity(e.time) || !(e.duration>0 && e.duration<=10) || e.id<=0 ||
                !(Abs(e.x)+Abs(e.z)+Abs(e.tx)+Abs(e.tz)<100000) ||
                ((e.action=="q" || e.action=="e") && !(e.radius>0 && e.radius<=100)))return;
            redDetails??=new RedDetails(this);
            redDetails.Add(e);
        }

        // One shared, bounded mesh. Do not instantiate individual strokes or
        // retain the whole network snapshot in the layer.
        sealed class RedDetails
        {
            struct Mark
            {
                public string action,from,to;
                public float start,life,radius;
                public Vector3 origin,at;
                public int seed;
                public bool includedInWave;
            }

            readonly Battlefield field;
            readonly Mark[] active=new Mark[96];
            readonly int[] history=new int[2048];
            readonly List<Vector3> vertices=new List<Vector3>(4096);
            readonly List<Vector3> coords=new List<Vector3>(4096);
            readonly List<Color32> colors=new List<Color32>(4096);
            readonly List<int> indices=new List<int>(6144);
            readonly MeshRenderer renderer;
            readonly Mesh mesh;
            readonly Material material;
            internal readonly Material columnInk;
            int used;
            Vector3 side,up;
            Matrix4x4 local;
            const float Circle=2*PI;
            static readonly Color Wine=new Color32(54,1,22,255);
            static readonly Color Red=new Color32(229,8,49,255);
            static readonly Color Peach=new Color32(255,168,139,255);
            internal int Count=>vertices.Count;

            internal RedDetails(Battlefield owner)
            {
                field=owner;
                var go=new GameObject("Court / Blood filigree",typeof(MeshFilter),typeof(MeshRenderer));
                go.transform.SetParent(owner.scene.transform,false);
                go.layer=owner.scene.gameObject.layer;
                mesh=new Mesh{name="Court / transient strokes"};
                mesh.MarkDynamic();
                go.GetComponent<MeshFilter>().sharedMesh=mesh;
                material=new Material(Resources.Load<Shader>("AshCrossroads/RedCourt/CourtFilament")){renderQueue=3007};
                var edge=Resources.Load<Shader>("RedColumnEdge");
                if(edge && edge.isSupported)columnInk=new Material(edge){renderQueue=3005};
                renderer=go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=material;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                renderer.enabled=false;
            }

            internal void Dispose()
            {
                if(renderer){renderer.enabled=false;DestroyOwned(renderer.gameObject);}
                DestroyOwned(mesh);DestroyOwned(material);
                if(columnInk)DestroyOwned(columnInk);
            }

            internal void Add(CombatEvent e)
            {
                int k=e.id&(history.Length-1);
                if(history[k]>=e.id)return;
                history[k]=e.id;
                int slot=used;
                if(used==active.Length)
                {
                    slot=0;
                    for(int j=1;j<used;j++)
                        if(active[j].start+active[j].life<active[slot].start+active[slot].life)slot=j;
                }
                else used++;
                var start=new Vector3(e.x,field.Height(e.x,e.z),e.z);
                var end=new Vector3(e.tx,field.Height(e.tx,e.tz),e.tz);
                if(e.action=="q")end.y=field.RedSurface(e);
                if(e.action=="e"){end=start;end.y=field.RedSurface(e);}
                active[slot]=new Mark{from=e.from,to=e.to,action=e.action,start=e.time,
                    life=e.duration,radius=e.radius,origin=start,at=end,seed=e.id&127};
            }

            // E owns its six birth billboards. Mark precisely those events
            // returned by the package matcher, irrespective of input ordering.
            // A simultaneous column birth must retain its own independent ink.
            internal void MarkWave(CombatEvent e, AshCrossroads.RedCourt.BloodRitePlayer wave)
            {
                int count=wave.BirthCount(e.id);
                for(int j=0;j<count;j++)
                {
                    string id=wave.Birth(e.id,j).UnitId;
                    for(int i=0;i<used;i++)
                    {
                        ref Mark p=ref active[i];
                        if(p.action=="spawn" && p.from==e.from && p.to==id && Abs(e.time-p.start)<.00001f)
                            p.includedInWave=true;
                    }
                }
            }

            internal void Sample(float time)
            {
                if(used==0 && vertices.Count==0)return;
                vertices.Clear();colors.Clear();coords.Clear();indices.Clear();
                var cam=field.camera;
                if(cam){side=cam.transform.right;up=cam.transform.up;local=renderer.transform.worldToLocalMatrix;}
                int keep=0;
                for(int i=0;i<used;i++)
                {
                    Mark a=active[i];
                    float age=time-a.start;
                    if(age>=a.life || a.includedInWave)continue;
                    // The game emits amberBreak only to viewers who witnessed
                    // its destruction. The dead amber is no longer in the view.
                    if(a.action!="amberBreak" && !field.VisibleRedFoot(a.from,out _))continue;
                    if(a.action=="q" && (!field.courts.TryGetValue(a.from,out var court) || court.IsPossessed(a.from)))continue;
                    if(a.action=="guard" || a.action=="drain")
                    {
                        if(!field.VisibleRedFoot(a.to,out a.at))continue;
                    }
                    if(a.action=="hit" && field.VisibleRedFoot(a.to,out var victim))a.at=victim;
                    active[keep++]=a;
                    if(age<0 || !cam || vertices.Count>12000)continue;
                    float t=age/a.life;
                    switch(a.action)
                    {
                        case "guard": Guard(a.at+up*2.75f,age);break;
                        case "drain": ReturnBlood(a.origin+up*1.1f,a.at+up*3.05f,t);break;
                        case "amber": case "spawn": Birth(a.at,t,a.action=="spawn",a.seed);break;
                        case "amberBreak": Splinters(a.at+up*1.3f,t,3.2f,13,a.seed);break;
                        case "hit": Splinters(a.at+up*2.2f,t,1.75f,5,a.seed);break;
                        case "q":
                            // Half-second damage pulses intensify over the mist's life.
                            float pulse=Repeat(age,.5f)*2;
                            if(age>=.5f && pulse<.65f)
                                Sweep(a.at,a.radius*(.74f+.25f*pulse/.65f),age,.14f,.18f+.42f*t,pulse/.65f);
                            break;
                        case "e":
                            // Follow the existing wave easing exactly. Accent the
                            // leading rim without drawing another moving edge.
                            Sweep(a.at,a.radius*(1-Pow(1-Clamp01(t*1.43f),3)),t*1.17f,.13f,.65f,t);
                            break;
                    }
                }
                if(keep<used)System.Array.Clear(active,keep,used-keep);
                used=keep;
                renderer.enabled=vertices.Count>0;
                if(!renderer.enabled)return;
                mesh.Clear(false);
                mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,coords);
                mesh.SetTriangles(indices,0,true);
            }

            // The red court's premultiplied filament shader uses UV.z 3 for
            // a tapered edge, 4 for broken ink. Paired strokes have a dark
            // body and a warm cutting edge, never a white projectile.
            void Pair(Vector3 p,Vector3 half,Color c,float u,bool join,float channel=3)
            {
                int n=vertices.Count;
                if(join)
                {
                    indices.Add(n-2);indices.Add(n-1);indices.Add(n);
                    indices.Add(n);indices.Add(n-1);indices.Add(n+1);
                }
                vertices.Add(local.MultiplyPoint3x4(p-half));vertices.Add(local.MultiplyPoint3x4(p+half));
                colors.Add(c);colors.Add(c);
                coords.Add(new Vector3(u,-1,channel));coords.Add(new Vector3(u,1,channel));
            }

            Vector3 Ray(float theta)=>side*Cos(theta)+up*Sin(theta);
            static Color Fade(Color c,float a){c.a=Clamp01(a);return c;}

            void Splinters(Vector3 p,float t,float scale,int count,int seed)
            {
                float start=1-Pow(1-t,3);
                for(int i=0;i<count;i++)
                {
                    float phase=i*2.39996f+seed*.81f;
                    Vector3 axis=Ray(phase),n=Ray(phase+PI*.5f);
                    Vector3 h=p+axis*(.78f+.23f*Sin(phase*7))*start*scale-up*(scale*.42f*t*t);
                    var w=n*scale*(.024f+.012f*Cos(i+seed))*(1-t);
                    var d=axis*scale*.2f*(1-t);
                    Pair(h-d,w*.05f,Fade(Wine,1-t),0,false);
                    Pair(h,w,Fade(i%3==0?Peach:Red,1-t*t),.64f,true);
                    Pair(h+d*.55f,Vector3.zero,Fade(Peach,1-t),1,true);
                }
            }

            void Sweep(Vector3 p,float radius,float spin,float width,float intensity,float t)
            {
                if(radius<=.01f)return;
                for(int j=0;j<4;j++)
                    for(int i=0;i<=16;i++)
                    {
                        float u=i/16f,phi=spin+j*PI*.5f+u*1.41f;
                        var dir=new Vector3(Cos(phi),0,Sin(phi));
                        var q=p+dir*radius+Vector3.up*.07f;
                        Pair(q,dir*(width*Sin(u*PI)),Fade(Color.Lerp(Red,Peach,u*u),intensity*(1-t*t)),u,i>0,4);
                    }
            }

            void Birth(Vector3 p,float t,bool spawn,int seed)
            {
                float r=spawn?2.82f:1.87f,rise=1-Pow(1-t,4);
                Sweep(p+Vector3.up*.08f,r*(.5f+.45f*rise),-t,r*.1f,.96f,t);
                for(int i=0;i<5;i++)
                {
                    float d=(i%2==0?-1:1)*(.28f+.135f*i);
                    for(int j=0;j<=8;j++)
                    {
                        float u=j/8f;
                        var q=p+up*(.15f+r*rise*(1.7f-.15f*i)*u)
                            +side*(r*d*(.62f+.72f*u-.66f*Sin(u*PI)));
                        var w=side*r*.095f*(1-t)*(1-u);
                        Pair(q,w,Fade(Color.Lerp(Wine,Red,u),.95f*(1-t*t)),u,j>0);
                    }
                }
                Splinters(p+up*.48f,t,r*.97f,7,seed);
            }

            void ReturnBlood(Vector3 from,Vector3 to,float t)
            {
                Vector3 normal=Vector3.Cross((to-from).normalized,field.camera.transform.forward);
                for(int i=-1;i<=1;i++)
                    for(int j=0;j<=15;j++)
                    {
                        float u=j/15f,v=Clamp01(t*1.35f-(1-u)*.35f);
                        Vector3 q=Vector3.Lerp(from,to,v)+Sin(PI*v)*(up*2.25f+normal*(.65f*i));
                        Pair(q,normal*((i==0?.19f:.09f)*Sin(PI*u)),Fade(i==0?Red:Peach,(1-t*t)*u),u,j>0);
                    }
            }

            void Guard(Vector3 center,float age)
            {
                for(int j=0;j<4;j++)
                    for(int layer=0;layer<3;layer++)
                        for(int i=0;i<=16;i++)
                        {
                            float u=i/16f;
                            var axis=Ray(age*2+j*Circle*.25f+u*(1.49f-.29f*layer));
                            var q=center+axis*(3.56f-.08f*layer);
                            var width=(layer==0?.38f:layer==1?.19f:.055f)*(.23f+Sin(u*PI)*.77f);
                            Pair(q,axis*width,Fade(layer==0?Wine:layer==1?Red:Peach,(1-age*age)*.98f),u,i>0,4);
                        }
            }
        }
    }
}
#endif
