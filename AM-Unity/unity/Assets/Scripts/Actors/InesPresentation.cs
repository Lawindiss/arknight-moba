using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        InesInk inesArt;
        const int InesFront=BattleEffectPool.ImpactOrder-4;
        static readonly Color InesShadow=new Color32(25,29,57,255);
        static readonly Color InesFire=new Color32(255,85,19,255);
        readonly List<CombatEvent> inesSignals=new List<CombatEvent>(12);
        readonly List<Unit> inesAnchors=new List<Unit>(8);
        readonly List<SentryDisc> inesDiscs=new List<SentryDisc>(3);
        readonly List<int> inesContacts=new List<int>(8);
        internal bool HasInesContact(int id)=>inesContacts.Contains(id);
        bool inesActive=>inesAnchors.Count>0 || inesSignals.Count>0;
        int inesLast;
        bool LightInes
        {
            get
            {
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                if(FxQuality257D.Level==0)return true;
#endif
                return inesSignals.Count>2 || bursts.Count+strikes.Count>3;
            }
        }
        void PrepareInes()
        {
            if(inesArt!=null)return;
            inesArt=new InesInk();
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            // Reserve only during load, sharing slots with all other operators.
            if(snapshot==null)pool.Reserve(32);
#endif
        }

        void ResetInes()
        {
            inesSignals.Clear();
            inesContacts.Clear();
            inesAnchors.Clear();
            inesLast=0;
        }

        bool ReturnRoot(CombatEvent root)
        {
            foreach(var e in snapshot.events)
                if(e!=null && e.type=="hit" && e.hero=="ines" && e.slot==2 &&
                   e.from==root.from && e.to==root.to && e.time==root.time)return true;
            return false;
        }

        void SyncInes()
        {
            inesAnchors.Clear();
            for(int i=inesSignals.Count-1;i>=0;i--)
            {
                var e=inesSignals[i];
                if(snapshot.time-e.time>=(e.type=="inesRoot149"?.64f:.24f) || Visible(e.from)?.hero!="ines" ||
                   e.type=="inesRoot149" && Visible(e.to)?.alive!=true)inesSignals.RemoveAt(i);
            }
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e==null || e.id<=inesLast || e.hero!="ines" || e.time>snapshot.time)continue;
                bool root=e.type=="inesRoot149";
                if(!root && (e.type!="inesPickup149" || e.teleport))continue;
                inesLast=e.id;
                if(root && ReturnRoot(e))continue;
                if(snapshot.time-e.time>=(root?.64f:.24f) || Visible(e.from)?.hero!="ines" ||
                   root && Visible(e.to)?.alive!=true)continue;
                if(inesSignals.Count==24)inesSignals.RemoveAt(0);
                inesSignals.Add(e);
            }
        }

        // Mode 21 accepts unassociated RGBA. Keep ribbons in the projected attack
        // plane, with foot contacts below actors and the knife edge above them.
        void InesStamp(Texture2D tex,Vector3 center,Quaternion facing,float w,float h,float opacity,int order=InesFront,Color? tint=null)
        {
            if(opacity<=.008f || w<=.01f || h<=.01f)return;
            Color c=tint??Color.white;c.a=Mathf.Clamp01(opacity);
            pool.Draw(center,facing,new Vector2(w,h),new Vector4(21,0,0,0),c,tex,fixedOrder:order);
        }
        static Quaternion Roll(float degrees)=>Quaternion.AngleAxis(degrees,Vector3.forward);

        void InesContact(Vector3 point,float t)
        {
            float fade=1-Ease(t);
            const float span=3.75f;
            var rot=camera.transform.rotation;
            var up=camera.transform.up;
            InesStamp(inesArt.haze,point+up*t*.47f,rot,span*(.7f+t*.52f),2.3f+t,fade*.82f,InesFront-1,InesShadow);
            var pierce=rot*Roll(28-7*t);
            InesStamp(inesArt.shards,point+pierce*Vector3.right*(.52f+.81f*t),pierce,span*(1+.21f*t),2.1f*fade,fade);
            if(!LightInes)
                InesStamp(inesArt.star,point,rot*Roll(-9),span*.74f,span*.67f,1-Ease((t-.08f)*1.68f),InesFront+1);
            if(LightInes)return;
            InesStamp(inesArt.cinders,point+up*(.38f+.87f*t),rot*Roll(6+17*t),
                span*(.65f+.68f*t),span*(.45f+.58f*t),fade,InesFront+2);
            for(int i=0;i<2;i++)
            {
                float a=27+137.5f*i;
                var q=rot*Roll(a);
                float distance=(.38f+1.72f*(1-(1-t)*(1-t)))*(i%2==0?1:.73f);
                InesStamp(inesArt.cut,point+q*Vector3.right*distance-up*t*t*.52f,q,
                    (.22f+fade*.62f)*(i==1?1.45f:1),.26f,fade,InesFront+1);
            }
        }

        void DrawInesStrike(Strike s,float t)
        {
            var e=s.launch;
            var lift=camera.transform.up*2.57f;
            var start=Ground(s.start)+lift;
            if(!OnScreen(start,4+s.axis.magnitude))return;
            PrepareInes();
            if(s.contact){inesContacts.Add(e.id);InesContact(start,t);return;}
            var target=Visible(e.to);
            if(target==null)return;
            // Homing basic attacks use the live visible destination, never an
            // inferred impact. Contact is a separate confirmed hit event.
            var axis=new Vector2(target.x,target.z)-s.start;
            if(axis.sqrMagnitude<.001f)axis=s.axis;
            var rot=Billboard(axis);
            var forward=rot*Vector3.right;
            var end=Ground(s.start+axis)+lift;
            float reach=Vector3.Distance(start,end);
            var tip=Vector3.Lerp(start,end,Mathf.Lerp(Mathf.Min(.28f,1.7f/Mathf.Max(1,reach)),1,t));
            float length=Mathf.Min(e.empowered?3.42f:3.16f,Vector3.Distance(start,tip)+.6f);
            var center=tip-forward*(length*.46f);
            float fade=1-Ease((t-.86f)/.18f);
            InesStamp(inesArt.haze,center,rot,length*1.22f,e.empowered?2.52f:1.45f,.90f*fade,InesFront-1,InesFire);
            InesStamp(inesArt.blade,center,rot,length,e.empowered?1.41f:1.15f,fade,InesFront+1);
            if(e.empowered)InesStamp(inesArt.cut,center,rot,length*.95f,.95f,fade,InesFront+2);
            if(!LightInes)
            {
                InesStamp(inesArt.star,tip-forward*.16f,camera.transform.rotation*Roll(9),
                    e.empowered?1.78f:1.18f,e.empowered?1.62f:.91f,fade,InesFront+2);
                if(e.empowered)
                {
                    InesStamp(inesArt.cinders,center-forward*(length*.42f),rot,length,1.14f,fade,InesFront);
                    InesStamp(inesArt.star,center-forward*(length*.46f),rot,1.04f,.69f,fade,InesFront+2,
                        new Color(.36f,.72f,1));
                }
            }
            if(!e.empowered)
            {
                if(!LightInes && t<.62f)
                    InesStamp(inesArt.shards,start+forward*.78f,rot,1.84f,.94f,1-Ease(t/.62f),InesFront+2);
                return;
            }
            bool left=Vector3.Dot(forward,camera.transform.right)<0;
            var hook=camera.transform.rotation*(left?Quaternion.Euler(0,180,0):Quaternion.identity);
            var at=start+hook*Vector3.right*.34f+camera.transform.up*.17f;
            float size=6.4f+1.69f*Ease(t*1.7f);
            InesStamp(inesArt.corona,at,hook*Roll(37-98*t),size*.94f,size,1-Ease((t-.28f)/.64f));
        }

        void DrawInes(Burst b,float age)
        {
            var c=b.cue;
            float t=age/b.length;
            var up=camera.transform.up;
            var face=camera.transform.rotation;
            var dest=Ground(c.target);
            if(!OnScreen(dest,6+(c.target-c.origin).magnitude))return;
            PrepareInes();
            if(c.hit)
            {
                inesContacts.Add(c.evt.id);
                InesContact(dest+up*2.44f,t);
                return;
            }
            if(c.evt.type!="inesCast149")return;
            var start=Ground(c.origin);
            var axis=Billboard(c.target-c.origin);
            var forward=axis*Vector3.right;
            float span=Vector3.ProjectOnPlane(dest-start,camera.transform.forward).magnitude;
            float fade=1-Ease(t);
            if(c.slot==0)
            {
                // Piercing Q resolves immediately. End the trail at the planted tip.
                var a=start+up*2.53f;
                var z=dest+up*.3f;
                Vector3 dir=Quaternion.Inverse(face)*(z-a);
                var aim=face*Roll(Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
                var mid=Vector3.Lerp(a,z,.5f+.32f*t);
                InesStamp(inesArt.blade,mid,aim,new Vector2(dir.x,dir.y).magnitude*(1-.64f*t),1.58f*fade,fade);
                InesStamp(inesArt.haze,z,face,4.5f,1.2f,fade,InesFront-2,InesShadow);
                InesStamp(inesArt.star,z,face*Roll(7),3.1f*fade,3.9f*fade,fade,InesFront+1);
                if(!LightInes)
                    InesStamp(inesArt.cinders,z+up*(.45f+2.4f*t),face,2.6f+2*t,1.1f+2.7f*t,fade);
                return;
            }
            if(c.slot==1)
            {
                var mid=Vector3.Lerp(start,dest,.5f+t*.25f)+up*1.91f;
                float width=span*(1-t*.55f);
                InesStamp(inesArt.haze,mid,axis,width+1,3.45f,fade*.95f,InesFront-2,InesShadow);
                InesStamp(inesArt.rift,mid,axis,width,3.55f*fade,fade,InesFront-1);
                InesStamp(inesArt.blade,mid,axis,width,1.62f*fade,fade*.84f);
                if(!LightInes)InesStamp(inesArt.cinders,mid+up*t,axis,width,2.5f+t,fade);
                bool left=Vector3.Dot(forward,camera.transform.right)<0;
                var swing=face*(left?Quaternion.Euler(0,180,0):Quaternion.identity)*Roll(-13+52*t);
                InesStamp(inesArt.sweep,dest+up*(1.45f+1.29f*t)-forward*.78f,swing,6.05f,4.45f,fade);
                return;
            }

        }

        // Keep the original atlas and contact timings. Attenuate overlapping
        // mist locally, without dimming a distant second hit or the opening spark.
        float InesReturn(Burst b,Vector3 at,float age,float opacity)
        {
            var c=b.cue;
            inesContacts.Add(c.evt.id);
            float phase=age/b.clip.duration;
            if(phase>.52f)return 1;
            float haze=.77f;
            foreach(var other in bursts)
            {
                var hit=other.cue;
                if(!hit.hit || hit.slot!=2 || hit.hero!="ines" || hit.evt.id==c.evt.id ||
                   Mathf.Abs(hit.time-c.time)>.2f)continue;
                haze-=.085f*Mathf.Clamp01(1-(hit.target-c.target).sqrMagnitude/100);
            }
            // Follow the expanding gold edge of the 2.5.10 sheet. Smooth out
            // the transition without extending the tail of the baked effect.
            float opacityIn=Ease((phase-.15f)/.13f);
            float edge=opacityIn*(1-Ease((phase-.32f)/.17f));
            if(edge>0)
            {
                PrepareInes();
                var rot=camera.transform.rotation;
                float span=b.clip.span;
                var center=at+Vector3.up*1.87f+rot*new Vector3(.026f,.032f,0)*span;
                float size=span*(.49f+.135f*Ease((phase-.16f)/.235f));
                InesStamp(inesArt.rim,center,rot*Roll(40-155*phase),size,size,edge*opacity);
            }
            return Mathf.Lerp(.94f,Mathf.Max(.54f,haze),Ease((phase-.1f)/.12f));
        }

        // Use a single terrain-fitted surface for both the mist and the border.
        // Only the inner UVs drift. A stationary sentry never resamples terrain.
        sealed class SentryDisc : IDisposable
        {
            const int Sides=96,Rings=8,Size=1+Sides*Rings;
            readonly Mesh mesh=new Mesh {name="Ines sentry field"};
            readonly Vector3[] vertices=new Vector3[Size];
            readonly Vector2[] uv=new Vector2[Size];
            readonly Vector2[] offsets=new Vector2[Size];
            Vector3 center;
            float radius;
            int tick=-1;

            public SentryDisc()
            {
                var indices=new int[3*Sides*(2*Rings-1)];
                int k=0;
                for(int i=0;i<Sides;i++)
                {
                    float a=i*(2*Mathf.PI/Sides);
                    var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    for(int j=0;j<Rings;j++)
                    {
                        int first=1+j*Sides,p=first+i,q=first+(i+1)%Sides;
                        offsets[p]=dir*((j+1f)/Rings);
                        indices[k++]=p;indices[k++]=q;indices[k++]=j==0?0:p-Sides;
                        if(j==0)continue;
                        indices[k++]=p-Sides;indices[k++]=q;indices[k++]=q-Sides;
                    }
                }
                for(int i=0;i<Size;i++)uv[i]=(Vector2.one+offsets[i])*.5f;
                mesh.MarkDynamic();
                mesh.vertices=vertices;
                mesh.uv=uv;
                mesh.triangles=indices;
            }

            public void Draw(BattleEffectPool pool,Vector3 at,float r,Func<float,float,float> height,Texture2D art,float now)
            {
                bool moved=radius!=r || !center.Equals(at);
                if(moved)
                {
                    center=at;radius=r;
                    for(int i=0;i<Size;i++)
                    {
                        var d=offsets[i]*r;
                        vertices[i]=new Vector3(d.x,height(at.x+d.x,at.z+d.y)-at.y,d.y);
                    }
                    mesh.vertices=vertices;
                    mesh.RecalculateBounds();
                }
                int frame=Mathf.FloorToInt(now*20);
                if(moved || tick!=frame)
                {
                    tick=frame;
                    float phase=frame*(.55f/20);
                    var drift=new Vector2(Mathf.Sin(phase),Mathf.Cos(phase))*Mathf.Min(.025f,.15f/r);
                    // The outer two rows stay pinned, including the entire gold ring.
                    for(int i=0;i<Size-2*Sides;i++)uv[i]=(Vector2.one+offsets[i])*.5f-drift;
                    mesh.uv=uv;
                }
                at.y+=.045f;
                pool.Draw(at,Quaternion.identity,Vector2.one,new Vector4(21,0,0,0),Color.white,
                    art,mesh:mesh,fixedOrder:4849);
            }

            public void Dispose()=>Battlefield.DestroyOwned(mesh);
        }

        void DrawInesReveal(float now)
        {
            if(snapshot.vision==null)return;
            int count=0;
            foreach(var u in inesAnchors)
            {
                if(u.kind!="sentry" || u.role!="inesSentry" || u.team!=team)continue;
                foreach(var v in snapshot.vision)
                {
                    if(v==null || v.kind!="sentry" || !(v.detectR>0 && v.r>0) ||
                       Mathf.Abs(v.x-u.x)>.001f || Mathf.Abs(v.z-u.z)>.001f)continue;
                    float r=Mathf.Min(v.detectR,v.r);
                    var at=Ground(new Vector2(v.x,v.z));
                    if(!OnScreen(at,r))break;
                    if(count==inesDiscs.Count)inesDiscs.Add(new SentryDisc());
                    inesDiscs[count++].Draw(pool,at,r,height,inesArt.reveal,now);
                    break;
                }
            }
        }

        void DrawInesWorld(float now)
        {
            PrepareInes();
            if(inesAnchors.Count>0)DrawInesReveal(now);
            var face=camera.transform.rotation;
            var up=camera.transform.up;
            foreach(var u in inesAnchors)
            {
                var at=Ground(new Vector2(u.x,u.z));
                if(!OnScreen(at,4))continue;
                bool blade=u.kind=="sentry";
                float wave=Mathf.Sin(now*4+u.x);
                if(!blade)
                {
                    var behind=face*(u.face<0?Quaternion.Euler(0,180,0):Quaternion.identity);
                    InesStamp(inesArt.mantle,at+up*(1.86f+.19f*wave)-behind*Vector3.right*1.54f,
                        behind*Roll(wave*4),4.82f,3.58f,.91f,4854);
                }
                InesStamp(inesArt.haze,at,face,blade?4.2f:5.5f,1.6f,.82f,4850,InesShadow);
                InesStamp(inesArt.orbit,at,face,blade?3.85f:4.76f,blade?1.51f:1.97f,.78f+.14f*wave,4851);
                InesStamp(inesArt.rift,at,face*Roll(3*wave),blade?7.4f:5.1f,blade?3.2f:2.5f,.95f,4852);
                if(LightInes)continue;
                float cycle=Mathf.Repeat(now*.82f+u.x*.23f,1);
                InesStamp(inesArt.cinders,at+up*(.47f+1.6f*cycle),face,blade?5.2f:4.6f,1.72f+cycle,
                    Mathf.Sin(cycle*Mathf.PI)*.91f,4853);
                if(blade)InesStamp(inesArt.star,at+up*(.35f+.14f*wave),face*Roll(-7),
                    2.33f,1.35f,.77f+.18f*wave);
            }
            foreach(var e in inesSignals)
            {
                var target=Visible(e.to);
                if(e.type=="inesRoot149" && target!=null)
                {
                    var at=Ground(new Vector2(target.x,target.z));
                    if(!OnScreen(at,4))continue;
                    float t=(now-e.time)/.64f;
                    float fade=1-Ease((t-.59f)/.41f);
                    float size=target.kind=="hero"?1:.69f;
                    for(int i=0;i<2;i++)
                    {
                        float side=i==0?-1:1;
                        var mid=at+up*(size*(1.25f+.42f*i+.36f*t));
                        var turn=face*Roll(i==0?37-10*t:-13+5*t);
                        float width=size*(5-1.73f*Ease(t*2)+.29f*t);
                        InesStamp(inesArt.thread,mid,turn,width,size*(i==0?2.76f:1.64f),i==0?fade:fade*.57f);
                        if(LightInes)continue;
                        float pos=(.43f-.8f*t)*side;
                        var glow=mid+turn*new Vector3(width*pos,-(1-4*pos*pos)*size*(i==0?.77f:.45f),0);
                        InesStamp(inesArt.star,glow,face*Roll(8),1.35f*size,1.05f*size,fade,InesFront+1,
                            i==0?Color.white:new Color(.42f,.86f,1));
                    }
                }
                else if(e.type=="inesPickup149")
                {
                    float t=(now-e.time)/.24f;
                    var at=Ground(new Vector2(e.x,e.z));
                    if(OnScreen(at,4))InesStamp(inesArt.star,at+up*(2.3f*t),face*Roll(12*t),4*(1-t),2.7f,1-t);
                }
            }
        }
    }
}
