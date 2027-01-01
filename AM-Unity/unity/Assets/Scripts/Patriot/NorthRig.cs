using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    // Animation is authored/evaluated on the skeleton at build time. The live mesh
    // interpolates only adjacent poses with the same attachment topology and draw order.
    sealed class NorthRig : IDisposable
    {
        sealed class Layout
        {
            internal Vector2[] uv;
            internal int[] indices;
        }
        sealed class Frame
        {
            internal Vector3[] points;
            internal Color32[] colors;
            internal Layout format;
        }
        sealed class Clip {internal float duration;internal Frame[] frames;}
        sealed class Library
        {
            internal readonly Dictionary<string,Clip> clips=new Dictionary<string,Clip>();
            internal Material material;
            internal Library(string path)
            {
                using var f=new MemoryStream(NorthAssets.ReadAsset("North/"+path+".bin"),false);
                using var r=new BinaryReader(f);
                if(r.ReadUInt32()!=0x3147524e)throw new IOException("North mesh signature");
                int count=r.ReadInt32();
                if(count<1||count>96)throw new IOException("North clips");
                for(int ci=0;ci<count;ci++)
                {
                    var name=r.ReadString();
                    var clip=new Clip { duration=r.ReadSingle(),frames=new Frame[r.ReadInt32()] };
                    var layouts=new Dictionary<int,Layout>();
                    for(int fi=0;fi<clip.frames.Length;fi++)
                    {
                        int key=r.ReadInt32(),n=r.ReadInt32();
                        var frame=clip.frames[fi]=new Frame {points=new Vector3[n],colors=new Color32[n]};
                        for(int j=0;j<n;j++)
                        {
                            frame.points[j]=new Vector3(r.ReadInt16()*.0625f,r.ReadInt16()*.0625f,0);
                            frame.colors[j]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                        }
                        if(!layouts.TryGetValue(key,out var format))
                        {
                            format=new Layout {indices=new int[r.ReadInt32()],uv=new Vector2[n]};
                            for(int j=0;j<n;j++)format.uv[j]=new Vector2(r.ReadUInt16()/65535f,r.ReadUInt16()/65535f);
                            for(int j=0;j<format.indices.Length;j++)format.indices[j]=r.ReadUInt16();
                            layouts.Add(key,format);
                        }
                        frame.format=format;
                    }
                    clips[name]=clip;
                }
                if(f.Position!=f.Length)throw new IOException("Invalid North mesh length");
                material=new Material(Shader.Find("Sprites/Default")){name="North/"+path};
                material.mainTexture=NorthAssets.Pic(path);
            }
        }
        static Library leader,shield;
        internal static void Warm()
        {
            if(leader!=null)return;
            leader=new Library("chieftain");
            shield=new Library("guard");
            foreach(var key in new[]{"Idle","Attack","Move_Begin","Move_Loop","Move_End","Die"})
                if(!shield.clips.ContainsKey(key))throw new IOException("缺少盾卫动作  "+key);
        }

        readonly Library lib;
        readonly bool guard;
        readonly Mesh mesh;
        readonly MeshRenderer image;
        readonly float scale;
        readonly Transform face;
        readonly Dictionary<int,Vector3[]> vertices=new Dictionary<int,Vector3[]>();
        readonly Dictionary<int,Color32[]> colors=new Dictionary<int,Color32[]>();
        Layout drawn;
        Unit u;
        bool flip,moving;
        float sinceDeath=-100,moveStart,lastMove=-10,walk,oldTime=-1,oldX,oldZ,attack=-10,fire,back;
        float lastTick,phase;
        int swing;
        bool stunned;
        float stunStart;
        public readonly float height;
        internal NorthRig(Transform anchor,Unit unit)
        {
            Warm();guard=unit.northGuard;lib=guard?shield:leader;
            height=guard?4.8f:8.18f;
            scale=height/(guard?GuardHeight:611f);
            flip=unit.team=="E";
            face=new GameObject(guard?"Column":"Wendigo").transform;face.SetParent(anchor,false);
            mesh=new Mesh {name=guard?"Guard mesh":"Leader mesh"};mesh.MarkDynamic();
            face.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            image=face.gameObject.AddComponent<MeshRenderer>();
            image.sharedMaterial=lib.material;
            image.receiveShadows=false;image.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            image.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
            image.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
            phase=guard?(unit.id[unit.id.Length-1]%5)*.23f:.0f;
        }
        const float GuardHeight=389f;
        static void Point(ref bool left,Vector3 right,float dx,float dz)
        {
            float side=right.x*dx+right.z*dz;
            if(Mathf.Abs(side)>.026f)left=side<0;
        }
        internal void Sync(Unit unit,Snapshot view,Quaternion angle,int order)
        {
            var right=angle*Vector3.right;
            if(image.sortingOrder!=order)image.sortingOrder=order;
            float now=view.time;
            var s=unit.PatriotState;
            if(!unit.alive && (u==null || u.alive))sinceDeath=now;
            if(u!=null && unit.alive && u.alive && now>oldTime)
            {
                float dx=unit.x-oldX,dz=unit.z-oldZ,d=Mathf.Sqrt(dx*dx+dz*dz);
                if(d>.024f && d<4f)
                {
                    if(now-lastMove>.16f)moveStart=now;
                    if(unit.stun<=0)Point(ref flip,right,dx,dz);
                    walk+=d/(guard?5.45f:8.4f);
                    lastMove=now;
                }
            }
            bool controlled=!guard && StunFeedback.Active(unit);
            if(controlled && (!stunned || now<oldTime))stunStart=now;
            stunned=controlled;
            if(!unit.alive || unit.stun>.0001f)attack=-10;
            moving=now-lastMove<.075f;
            var a=unit.attack188;
            if(a!=null && stunned)swing=a.id;
            else if(a!=null && a.phase=="cancelled")attack=-10;
            else if(a!=null && a.id!=swing && a.phase!="cancelled" && now<a.endAt+.05f)
            {
                swing=a.id;attack=a.startedAt;fire=Mathf.Max(a.launchAt,attack+.07f);back=Mathf.Max(fire+.2f,Mathf.Min(fire+.5f,a.endAt));
            }
            if(a!=null && now<back && now>=attack && attack>=0 && view.units!=null)
                foreach(var target in view.units)
                    if(target.id==a.target){Point(ref flip,right,target.x-unit.x,target.z-unit.z);break;}
            if(s!=null && !string.IsNullOrEmpty(s.action) && s.last>attack-.0001f)
            {
                attack=-10;
                if(s.action!="raise"&&s.action!="standard"&&s.action!="call")Point(ref flip,right,s.dx,s.dz);
            }
            if(guard&&unit.guardAttack>0&&now-unit.guardAttack<.73f)Point(ref flip,right,unit.guardX,unit.guardZ);
            face.localScale=new Vector3(flip?-scale:scale,scale,scale);
            oldTime=lastTick=now;oldX=unit.x;oldZ=unit.z;u=unit;
            Animate(now);
        }
        void Loop(string clip,float elapsed)
        {
            if(!lib.clips.TryGetValue(clip,out var c))c=lib.clips["Idle"];
            Sample(c,Mathf.Repeat(elapsed/c.duration,1));
        }
        void Once(string clip,float f)
        {
            if(!lib.clips.TryGetValue(clip,out var c))c=lib.clips["Idle"];
            Sample(c,Mathf.Clamp01(f));
        }
        internal Vector3 weaponPoint;
        internal float swingLight;
        internal bool holding;
        void WeaponTip(short[] path,float progress)
        {
            float x=Mathf.Clamp01(progress)*120;
            int i=Mathf.Min(119,(int)x),j=i*2;
            float a=Mathf.Lerp(path[j],path[j+2],x-i),b=Mathf.Lerp(path[j+1],path[j+3],x-i);
            weaponPoint=face.TransformPoint(new Vector3(a,b,0));
        }
        internal void Animate(float clock)
        {
            if(u==null||!image||!face.gameObject.activeInHierarchy)return;
            swingLight=0;holding=false;
            float now=Mathf.Clamp(clock,lastTick,lastTick+.095f);
            if(!u.alive){Once("Die",(now-sinceDeath)/(guard?.9f:1.25f));return;}
            if(guard)
            {
                if(u.guardAttack>0 && now-u.guardAttack<.73f)
                {
                    const float impact=.933f/1.7f;
                    float t=now-u.guardAttack;
                    float q=t<=.4f?impact*Mathf.Clamp01(t/.4f):Mathf.Lerp(impact,1,(t-.4f)/.33f);
                    Once("Attack",q);
                }
                else if(moving && now-moveStart<.16f)Once("Move_Begin",(now-moveStart)/.16f);
                else if(moving)Loop("Move_Loop",(now-moveStart-.16f)*1.56f);
                else if(now-lastMove>=.075f && now-lastMove<.25f && lastMove-moveStart>=.1f
                    && (u.guardAttack<=0 || u.guardAttack<lastMove-.72f))
                    Once("Move_End",(now-lastMove-.075f)/.175f);
                else Loop("Idle",now+phase);
                return;
            }
            var s=u.PatriotState;
            bool rage=s?.destroy==true;
            if(stunned){Loop(rage?"Reel_2":"Reel_1",now-stunStart);return;}
            if(s!=null && !string.IsNullOrEmpty(s.action) && s.last>attack-.0001f)
            {
                float t=Mathf.Clamp01((now-s.last)/Mathf.Max(.01f,s.until-s.last));
                switch(s.action)
                {
                    case "raise":Once("Raise",t);return;
                    case "dash":Once(rage?"Rush_2":"Rush_1",t);return;
                    case "shift":Loop(rage?"Move_2":"Move_1",walk+(now-lastTick)*1.8f);return;
                    case "thrust":Once("Drive",t);return;
                    case "standard":Once("Rally",t*.55556f);return;
                    case "call":Once("Rally",.55556f+.44444f*t);return;
                    case "hold":
                        // Bring the spear overhead during the wind-up. The light
                        // follows the sampled blade rather than a fixed body point.
                        float lift=Mathf.Lerp(.013f,.476f,Mathf.Pow(t,.7f));
                        Once("Skill",lift);holding=true;WeaponTip(NorthTipPath.Throw,lift);return;
                    case "release":Once("Skill",.48f+.52f*t);return;
                }
            }
            if(attack>=0 && now<=back && (now<fire||!moving||now<fire+.08f))
            {
                float launch=rage?.418f:.450f;
                float t=now<fire?launch*Mathf.InverseLerp(attack,fire,now):Mathf.Lerp(launch,1,Mathf.InverseLerp(fire,back,now));
                Once(rage?"Attack_2":"Attack_1",t);
                WeaponTip(rage?NorthTipPath.Rage:NorthTipPath.March,t);
                swingLight=Mathf.InverseLerp(attack,fire,now)*Mathf.Clamp01(1-(now-fire)*6);
                return;
            }
            if(moving)Loop(rage?"Move_2":"Move_1",walk+(now-lastTick)*1.8f);
            else Loop(rage?"Idle_2":"Idle_1",now);
        }
        void Sample(Clip c,float t)
        {
            float f=t*(c.frames.Length-1);
            int k=(int)f;
            var a=c.frames[k];var b=c.frames[Mathf.Min(c.frames.Length-1,k+1)];
            float blend=f-k;
            if(a.format!=b.format){if(blend>.5f)a=b;else b=a;blend=0;}
            int n=a.points.Length;
            if(!vertices.TryGetValue(n,out var v))vertices[n]=v=new Vector3[n];
            if(!colors.TryGetValue(n,out var col))colors[n]=col=new Color32[n];
            for(int j=0;j<n;j++)
            {
                v[j]=Vector3.LerpUnclamped(a.points[j],b.points[j],blend);
                col[j]=Color32.LerpUnclamped(a.colors[j],b.colors[j],blend);
            }
            bool update=drawn!=a.format;
            if(update)mesh.Clear(false);
            mesh.vertices=v;mesh.colors32=col;
            if(update){mesh.uv=a.format.uv;mesh.triangles=a.format.indices;drawn=a.format;}
        }
        internal bool FinishShield(float now)
        {
            if(sinceDeath<0)sinceDeath=now;
            float progress=(now-sinceDeath)/.9f;
            if(progress>=1)return false;
            Once("Die",progress);
            return true;
        }
        public void Dispose(){if(mesh)UnityEngine.Object.Destroy(mesh);}
    }
    public sealed partial class Battlefield
    {
        // Detached visual bodies never retain a health bar, collision or selection.
        readonly List<Actor> retiredShields=new List<Actor>(3);
        bool RetireShield(Actor a,Snapshot view,string team)
        {
            if(a.north==null||a.unit?.northGuard!=true||!a.root.activeSelf)return false;
            bool observed=a.unit.team==team||view.time>=a.unit.guardEnd-.0001f;
            if(!observed && view.events!=null)foreach(var e in view.events)
                if(e.type=="north"&&e.phase=="depart"&&e.from==a.unit.id){observed=true;break;}
            if(!observed || !a.north.FinishShield(view.time))return false;
            if(a.shadow!=null)a.shadow.enabled=false;
            retiredShields.Add(a);
            return true;
        }
        void PaintDepartures(float now)
        {
            for(int k=retiredShields.Count-1;k>=0;k--)
            {
                var a=retiredShields[k];
                if(a.north.FinishShield(now))continue;
                RemoveActor(a);retiredShields.RemoveAt(k);
            }
        }
        Actor SpawnNorth(Unit u,string art)
        {
            var a=new Actor {art=art,spawnVersion=u.spawnVersion163,root=new GameObject(u.id)};
            a.root.transform.SetParent(scene.transform,false);
            a.image=a.root.AddComponent<SpriteRenderer>();a.baseColor=a.drawnColor=Color.white;
            a.shadow=HeroShadow(a.root.transform);
            a.shadow.transform.localScale=Vector3.one*(u.northGuard?.94f:1.84f);
            a.baseScale=Vector3.one;
            a.north=new NorthRig(a.root.transform,u);
            return a;
        }
    }
}
