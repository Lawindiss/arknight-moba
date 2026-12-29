#if UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    [Serializable] public sealed class SoloFields102
    {
        public bool enabled;
        public Channel102[] fields;
    }
    [Serializable] public sealed class Channel102
    {
        public bool fire,windup,glow,dawn;
        public float qLeft,eLeft;
        public string owner,team;
        public float x,z,dx,dz,width,length,hx,hz,start,end,speed;
        public float[] born;
    }
    public partial class Snapshot { public SoloFields102 solo102; }
    public partial class CombatEvent { public bool whiff; }

    // Snapshot must have the same serialized fields in the Editor and the player.
#if !UNITY_EDITOR
    internal sealed partial class SkillPresentation
    {
        // The same pool and atlas pass as normal skills. The two projected
        // channels are rebuilt from current state, never timers or old events.
        readonly List<Mesh> strips102=new List<Mesh>();
        readonly Vector2[] clipA102=new Vector2[12],clipB102=new Vector2[12],uv102=new Vector2[12];
        readonly Vector3[] vertices102=new Vector3[12];
        int used102;

        void Channels102(float now)
        {
            used102=0;
            var source=snapshot.solo102;
            if(source?.enabled!=true || source.fields==null)return;
            int count=0;
            foreach(var f in source.fields)
            {
                if(++count>10)break;
                if(f==null || !(Mathf.Abs(f.x)<512 && Mathf.Abs(f.z)<512))continue;
                var center=new Vector2(f.x,f.z);
                var caster=string.IsNullOrEmpty(f.owner)?null:Visible(f.owner);
                if(f.dawn){if(!inkSolo124 || !ready124)Dawn123(f,caster,now);continue;}
                if(f.glow){Glow105(f,caster,now);continue;}
                if(f.fire)
                {
                    if(caster?.hero!="talulah" || !caster.alive || caster.kind!="hero" || caster.team!=f.team)continue;
                    Fire102(f,center,now);
                }
                else if(f.start<=now && now<f.end && f.end-f.start<=4.51f)
                    Whirlpool102(f,center,caster,now-f.start);
            }
        }

        // A narrow gilt corona below the feet, with two rising flecks at the
        // edges of the cloak. Release contracts in the last 320 ms of the live
        // timer. Never leave a detached, position-revealing particle on death.
        void Dawn123(Channel102 f,Unit caster,float now)
        {
            if(caster?.hero!="mlynar" || !caster.alive || caster.kind!="hero" || caster.team!=f.team)return;
            float left=f.end-now;
            if(!(left>0 && left<17.1f))return;
            var at=Ground(new Vector2(caster.x,caster.z));
            if(!OnScreen(at,5))return;
            float size=Mathf.SmoothStep(.24f,1,left/.32f), fade=Mathf.Clamp01(left/.17f);
            float alpha=fade*(caster.id==viewer?.88f:.63f);
            float pulse=.5f+.5f*Mathf.Sin(now*5.3f);
            pool.Draw(at,Horizontal,Vector2.one*((8.8f+.44f*pulse)*size),
                new Vector4(8,.25f,0,now*3.3f),new Color(1,.53f,.05f,alpha),fixedOrder:-39);
            var cam=camera.transform;
            for(int i=0;i<2;i++)
            {
                float t=Mathf.Repeat(now*1.34f+i*.5f,1);
                var point=at+cam.right*((i==0?-1:1)*size*(1.92f+.48f*t))+cam.up*(.39f+3.3f*t);
                pool.Draw(point,cam.rotation*Quaternion.AngleAxis(i==0?80:100,Vector3.forward),
                    new Vector2(2.8f,.84f),new Vector4(10,0,0,0),
                    new Color(1,.69f,.12f,alpha*Mathf.Sin(t*Mathf.PI)),fixedOrder:BattleEffectPool.ImpactOrder-1);
            }
        }

        void Whirlpool102(Channel102 f,Vector2 p,Unit caster,float age)
        {
            // The windup fixes the target. During the channel only the
            // caster accent follows the owner; neither layer follows a victim.
            var at=Ground(p);
            bool friendly=f.team==team;
            const float radius=6f; // Gladiia pulse and finisher in 2.5.4
            var ink=friendly?new Color(.16f,.80f,1,.68f):new Color(.98f,.39f,.31f,.70f);
            if(OnScreen(at,radius))
            {
                var style=library.Lookup("gladiia",2);
                float opening=age+(f.windup?0:.4f);
                var clip=style?.cast;
                if(clip!=null && opening<clip.duration)
                    DrawClip(clip,SkillLibrary.Resolve(clip),opening,at,Vector2.right,false);
                if(f.windup)
                {
                    pool.Draw(at,Horizontal,Vector2.one*(2.22f*radius),
                        new Vector4(5,.12f+age*.81f,0,1.86f),ink,fixedOrder:-39);
                    return;
                }
                if(!ElementWater(at,radius,age,f.end-f.start-age,friendly))
                {
                Undertow257(at,radius,age,f.end-f.start-age,friendly);
                float turn=age*2.6f, pulse=Mathf.Repeat(age,1.5f)/1.5f;
                float surge=Mathf.SmoothStep(0,1,Mathf.Clamp01((pulse-.73f)*3.71f));
                pool.Draw(at,Horizontal,Vector2.one*(2.26f*radius),
                    new Vector4(5,.30f+.1f*surge,0,turn*5),ink,fixedOrder:-40);
                // Three staggered curved wakes turn inwards every pulse.
                // The dark water bed keeps them legible on bright flagstones.
                pool.Draw(at,Horizontal,Vector2.one*(radius*1.98f),
                    new Vector4(5,.25f,0,-turn*3),new Color(.02f,.18f,.34f,.72f),fixedOrder:-41);
                for(int i=0;i<3;i++)
                {
                    float phase=Mathf.Repeat(pulse+i/3f,1);
                    float fade=Mathf.Sin(phase*Mathf.PI);
                    var rot=Quaternion.AngleAxis(120*i-57.29578f*turn,Vector3.up)*Horizontal;
                    pool.Draw(at,rot,Vector2.one*(radius*(2.30f-1.5f*phase)),
                        new Vector4(4,.39f,1.21f,turn),new Color(.36f,.86f,1,.61f*fade),fixedOrder:-38);
                }
                }
            }
            if(f.windup || caster?.hero!="gladiia" || !caster.alive || caster.kind!="hero" || caster.team!=f.team)return;
            var feet=Ground(new Vector2(caster.x,caster.z));
            if(element!=null && inkSolo124 && FxQuality257D.Level>0 && OnScreen(feet,6))
                SourceWaveE(8,feet+up124*1.18f,11,age*1.41f,.68f,-26);
            if(OnScreen(feet,3))
                pool.Draw(feet,Horizontal,Vector2.one*5.4f,new Vector4(8,.28f,0,-age*3.5f),
                    new Color(.43f,.82f,1,.48f),fixedOrder:-37);
        }

        void Fire102(Channel102 f,Vector2 origin,float now)
        {
            var axis=new Vector2(f.dx,f.dz);
            if(!(axis.sqrMagnitude>.99f && axis.sqrMagnitude<1.01f &&
                 f.width>0 && f.width<=64 && f.length>0 && f.length<=64 &&
                 f.hx>0 && f.hx<512 && f.hz>0 && f.hz<512))return;
            axis.Normalize();
            var side=new Vector2(-axis.y,axis.x);
            float half=f.width*.5f;
            var at=Ground(origin);
            if(!OnScreen(at,f.length+half))return;
            bool rain=f.speed>0;
            if(!rain && !(f.start<=now && now<f.end && f.end-f.start<=5.01f))return;
            if(rain && (f.born==null || !(f.speed<=80)))return;

            // The source renderer shares one clipped perimeter between the
            // telegraph and live rain. Never draw a launch during the charge.
            int n=Clip102(f,origin,axis*f.length,side*half);
            if(n<3)return;
            float age=now-f.start;
            // Keep the bright line centered on the clipped hit boundary. A
            // symmetric dark keyline leaves both sides legible on pale tiles.
            // Compensate the keyline alone for the 56-degree ground projection.
            var edge=rain?new Color(.973f,.671f,.345f,.36f):
                new Color(1f,.75f,.32f,.955f+.04f*Mathf.Sin(5*age));
            for(int i=0;i<n;i++)
            {
                Vector2 a=clipA102[i], b=clipA102[(i+1)%n], d=b-a;
                if(d.sqrMagnitude<.0001f)continue;
                var rot=Quaternion.AngleAxis(-Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,Vector3.up)*Horizontal;
                float stroke=rain?.115f:Mathf.Clamp(camera.orthographicSize*.012f,.17f,.34f);
                if(!rain)
                    pool.Draw(Ground((a+b)*.5f),rot,new Vector2(d.magnitude,stroke*(2.60f+.68f*d.x*d.x/d.sqrMagnitude)),
                        new Vector4(21,0,0,0),new Color(.16f,.042f,.036f,.92f),Texture2D.whiteTexture,fixedOrder:-41);
                pool.Draw(Ground((a+b)*.5f),rot,new Vector2(d.magnitude,stroke),
                    new Vector4(21,0,0,0),edge,Texture2D.whiteTexture,fixedOrder:-40);
            }
            if(!rain)
            {
                float t=Mathf.Clamp01(age/(f.end-f.start));
                pool.Draw(at,Horizontal,Vector2.one*(6.4f+1.4f*t),
                    new Vector4(8,.31f,0,age*4),new Color(1,.38f,.09f,.72f),fixedOrder:-37);
                pool.Draw(at,Horizontal,Vector2.one*(8.3f-4*t),
                    new Vector4(5,.17f+.19f*t,0,-age*3),new Color(1,.64f,.27f,.57f),fixedOrder:-38);
                return;
            }

            var clip=library.Lookup("talulah",2)?.cast;
            var texture=SkillLibrary.Resolve(clip);
            for(int i=0;i<f.born.Length && i<5;i++)
            {
                float elapsed=now-f.born[i], distance=elapsed*f.speed;
                if(!(elapsed>=0 && distance<f.length))continue;
                // Keep the existing launch accent, once per real wave.
                if(elapsed<.49f)
                {
                    float reach=Mathf.Min(.49f*f.speed,f.length);
                    if(Mathf.Abs(axis.x)>.0001f)reach=Mathf.Min(reach,(f.hx-Mathf.Sign(axis.x)*origin.x)/Mathf.Abs(axis.x));
                    if(Mathf.Abs(axis.y)>.0001f)reach=Mathf.Min(reach,(f.hz-Mathf.Sign(axis.y)*origin.y)/Mathf.Abs(axis.y));
                    var rot=Quaternion.AngleAxis(-Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg,Vector3.up)*Horizontal;
                    if(reach>.25f)pool.Draw(Ground(origin+axis*(reach*.5f)),rot,new Vector2(reach,6.9f),
                        new Vector4(3,elapsed/.49f,0,1.86f),new Color(1,.30f,.16f,.31f),fixedOrder:-38);
                }
                if(!texture)continue;
                DrawFront102(f,origin+axis*distance,axis,side,texture,distance/f.length);
            }
        }

        // Horizontal source centre per active atlas tile, measured on the
        // packed coverage channel. The baked front moves within the clip.
        // Remove that offset before placing it at the actual wave distance.
        static readonly float[] front102={124,135,148,158,166,175,183,189,193,197,202,203,205,207};
        void DrawFront102(Channel102 f,Vector2 center,Vector2 axis,Vector2 side,Texture2D tex,float t)
        {
            int frame=Mathf.Min(front102.Length-1,(int)(t*front102.Length));
            float span=f.width*.5f;
            var at=Ground(center);
            if(!OnScreen(at,span+6))return;
            int n=Clip102(f,center-axis*7,axis*13,side*span);
            if(n<3)return;
            for(int j=0;j<vertices102.Length;j++)
            {
                var p=clipA102[j<n?j:0];
                var d=p-center;
                vertices102[j]=Ground(p)-at;
                // The seven fire columns occupy the middle 64 of 256 rows.
                uv102[j]=new Vector2(front102[frame]/256f+Vector2.Dot(d,axis)/42,
                    .5f+.25f*Vector2.Dot(d,side)/f.width);
            }
            if(used102==strips102.Count)
            {
                var m=new Mesh{name="Rain front 102"};
                m.MarkDynamic();
                m.vertices=vertices102;
                var indices=new int[(vertices102.Length-2)*3];
                for(int i=0;i<indices.Length;i+=3){ indices[i+1]=2+i/3; indices[i+2]=1+i/3; }
                m.triangles=indices;
                strips102.Add(m);
            }
            var strip=strips102[used102++];
            strip.vertices=vertices102;
            strip.uv=uv102;
            strip.RecalculateBounds();
            pool.Draw(at,Quaternion.identity,Vector2.one,new Vector4(0,frame,.064f,0),
                new Color(1,1,1,.90f),tex,mesh:strip,fixedOrder:-36);
        }

        // Sutherland-Hodgman against exactly the map rectangle of rainContact.
        // Two convex rectangles intersect in at most 8 distinct points.
        int Clip102(Channel102 f,Vector2 a,Vector2 length,Vector2 half)
        {
            clipA102[0]=a-half;clipA102[1]=a+length-half;
            clipA102[2]=a+length+half;clipA102[3]=a+half;
            int n=Side102(clipA102,4,clipB102,Vector2.right,f.hx);
            n=Side102(clipB102,n,clipA102,Vector2.left,f.hx);
            n=Side102(clipA102,n,clipB102,Vector2.up,f.hz);
            return Side102(clipB102,n,clipA102,Vector2.down,f.hz);
        }

        static int Side102(Vector2[] src,int n,Vector2[] dst,Vector2 normal,float limit)
        {
            if(n<3)return 0;
            int used=0;
            Vector2 prev=src[n-1];
            float a=Vector2.Dot(normal,prev)-limit;
            for(int i=0;i<n;i++)
            {
                Vector2 point=src[i];
                float b=Vector2.Dot(normal,point)-limit;
                if((a>0)!=(b>0))dst[used++]=Vector2.Lerp(prev,point,a/(a-b));
                if(b<=0)dst[used++]=point;
                a=b;prev=point;
            }
            return used;
        }
    }
#endif
}
#endif
