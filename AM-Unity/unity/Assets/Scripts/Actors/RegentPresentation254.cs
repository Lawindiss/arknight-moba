#if UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;
using UnityEngine;
using Cue=AshLan.SkillEventRouter.Cue;

namespace AshLan
{
    [Serializable] public sealed class TheresisVisualShield
    {
        public string id;
        public float value,max,until;
    }
    [Serializable] public sealed class TheresisVisualState { public TheresisVisualShield shield; }
    public partial class Unit { public TheresisVisualState theresis; }
    public partial class CombatEvent
    {
        public string orbId;
        public float speed,range;
        public bool clone;
    }

    internal sealed partial class SkillPresentation
    {
        // Use the original timeline (seconds, not the frame count of the PC).
        // The body and three shades can share a castId, but never a source.
        enum Stage { Aim, Wave, Cut, Orb, Contact, Aid }
        struct Stroke
        {
            public Stage stage;
            public string from,to,id;
            public bool shade;
            public Vector2 start,dir;
            public float at,until,distance,speed;
        }
        struct Sheet
        {
            public SkillLibrary.Clip clip;
            public int cols,rows;
            public float fps;
        }
        Sheet[] regent;
        readonly Stroke[] regentFx=new Stroke[64];
        int regentCount,regentLast;
        readonly List<Unit> shields=new List<Unit>(4);
        const int RegentOrder=BattleEffectPool.ImpactOrder-12;

        static bool NativeSheet(int n)=>n==2 || n==3 || n==4 || n==6 || n>=11;
        // Visible pixel bounds across ALL 32 frames (origin at top left).
        // Subtracting the transparent margins must not move a shadow's blade.
        static readonly Rect[] ShadePixels={
            new Rect(16,168,364,236),new Rect(132,168,364,236),
            new Rect(208,160,84,212),new Rect(220,224,88,236)
        };

        void PrepareRegent()
        {
            if(regent!=null)return;
            regent=new Sheet[15];
            void Add(int n,string key,int fps,int rows=4,int cols=4)
            {
                var clip=new SkillLibrary.Clip{name=(NativeSheet(n)?"Focus15/":"Regent/")+key};
                regent[n]=new Sheet{clip=clip,cols=cols,rows=rows,fps=fps};
                library.QueuePresentationClip(clip);
            }
            Add(0,"q-cast",32);
            Add(1,"q-ground",30,6);
            Add(2,"q-release",32);
            Add(3,"q-wave",24);
            Add(4,"e-orb",24,8);
            Add(5,"e-orb-buff",24,6);
            Add(6,"e-shield",20,5,8);
            Add(7,"shade-cast",32);
            Add(8,"shade-range",32);
            Add(9,"shade-release",24);
            Add(10,"shade-release-up",24);
            Add(11,"shade-wave-right",24,8);
            Add(12,"shade-wave-left",24,8);
            Add(13,"shade-wave-up",24,8);
            Add(14,"shade-wave-down",24,8);
        }

        bool HandlesRegent(Cue cue)
        {
            if(cue.slot==2 && !cue.hit)return true; // Real clone spawn animation owns R.
            if(cue.slot==1 && !cue.hit && Visible(cue.from)?.theresis?.shield?.value>0)return true;
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e==null || e.from!=cue.from || Mathf.Abs(e.time-cue.time)>.001f)continue;
                if(cue.slot==0 && e.type=="theresisQ" && (cue.hit?e.phase=="hit" && e.to==cue.to:e.phase=="cast"))return true;
                if(cue.slot==1 && e.type=="theresisE" && (cue.hit?e.phase=="orbHit" && e.to==cue.to:e.phase=="orbLaunch" || e.phase=="shieldStart"))return true;
            }
            return false;
        }

        void ResetRegent()
        {
            Array.Clear(regentFx,0,regentCount);
            regentCount=regentLast=0;
            shields.Clear();
        }

        void DropRegent(int i)
        {
            regentFx[i]=regentFx[--regentCount];
            regentFx[regentCount]=default;
        }

        void PushRegent(Stroke fx)
        {
            if(snapshot.time>=fx.until)return;
            if(regentCount==regentFx.Length)
            {
                // Discard secondary sparks before primary flight paths.
                if(fx.stage==Stage.Cut || fx.stage==Stage.Contact)return;
                int oldest=0;
                for(int i=1;i<regentCount;i++)if(regentFx[i].until<regentFx[oldest].until)oldest=i;
                DropRegent(oldest);
            }
            regentFx[regentCount++]=fx;
        }

        void SyncRegent()
        {
            shields.Clear();
            foreach(var unit in snapshot.units??Array.Empty<Unit>())
            {
                if(unit?.hero!="theresis" || unit.kind!="hero" || !unit.alive)continue;
                PrepareRegent();
                var shield=unit.theresis?.shield;
                if(shield!=null && shield.value>0 && shield.until>snapshot.time)shields.Add(unit);
            }
            for(int i=regentCount-1;i>=0;i--)
            {
                var f=regentFx[i];
                var u=Visible(f.from);
                if(snapshot.time>=f.until || u==null || (f.shade?u.kind!="theresisClone":u.hero!="theresis") ||
                   (!u.alive && f.stage==Stage.Aim) || (f.to!=null && Visible(f.to)==null))DropRegent(i);
            }
            int high=regentLast;
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e==null || e.id<=regentLast || e.time>snapshot.time+.001f)continue;
                bool orb=e.type=="theresisE";
                if(!orb && e.type!="theresisQ")continue;
                high=Math.Max(high,e.id);
                if(e.time<snapshot.time-1.6f)continue;
                var source=Visible(e.from);
                if(source==null || (source.hero!="theresis" && source.kind!="theresisClone"))continue;
                PrepareRegent();
                var id=orb?e.orbId:e.castId;
                var f=new Stroke{from=e.from,id=id,at=e.time,shade=source.kind=="theresisClone"};
                bool launch=e.phase=="launch" || e.phase=="orbLaunch";
                bool end=e.phase=="end" || e.phase=="orbHit" || e.phase=="orbEnd";
                if(launch || end)
                {
                    for(int i=regentCount-1;i>=0;i--)
                    {
                        var old=regentFx[i];
                        if(old.id!=id || old.from!=e.from)continue;
                        if(orb && old.stage==Stage.Orb || !orb && old.stage==Stage.Aim)DropRegent(i);
                        else if(!orb && end && old.stage==Stage.Wave)
                            regentFx[i].until=Mathf.Min(old.until,e.time+.09f);
                    }
                }
                if(e.phase=="hit" || e.phase=="orbHit")
                {
                    var target=Visible(e.to);
                    if(target==null)continue;
                    f.to=e.to;f.start=new Vector2(e.x,e.z);f.until=e.time+.65f;
                    f.stage=orb?Stage.Contact:Stage.Cut;
                    PushRegent(f);
                    if(orb && source.team==target.team)
                    {
                        f.stage=Stage.Aid; f.until=e.time+1; PushRegent(f);
                    }
                    continue;
                }
                if(!launch && e.phase!="cast")continue;
                if(e.fromPoint==null || e.toPoint==null)continue;
                f.start=new Vector2(e.fromPoint.x,e.fromPoint.z);
                var delta=new Vector2(e.toPoint.x,e.toPoint.z)-f.start;
                if(delta.sqrMagnitude<.0001f)continue;
                f.dir=delta.normalized;
                f.distance=Mathf.Min(delta.magnitude,e.range>0?e.range:delta.magnitude);
                f.speed=e.speed>0?e.speed:orb?22:36;
                f.stage=orb?Stage.Orb:launch?Stage.Wave:Stage.Aim;
                f.until=e.time+(launch?f.distance/f.speed+(orb?.10f:.09f):(e.windup>0?e.windup:.45f));
                PushRegent(f);
            }
            regentLast=high;
        }

        Vector4 bladeFocus;
        // Two real, distinct sword fronts near the local operator. Clones
        // alone must not attenuate the normal Q or its single-caster R combo.
        Vector4 CrossingBlades(float now)
        {
            if(regentCount<2 || string.IsNullOrEmpty(viewer))return default;
            var player=Visible(viewer);
            if(player==null || !player.alive)return default;
            var foot=new Vector2(player.x,player.z);
            string first=null;
            float weight=0;
            for(int j=0;j<regentCount;j++)
            {
                var f=regentFx[j];
                if(f.shade || f.stage!=Stage.Wave || now<f.at || now>=f.until)continue;
                var tip=f.start+f.dir*Mathf.Min((now-f.at)*f.speed,f.distance);
                var strength=Mathf.Clamp01((16-Vector2.Distance(tip,foot))*.19f)*Mathf.Clamp01((f.until-now)/.09f);
                if(strength<=0)continue;
                if(first==null){first=f.from;weight=strength;continue;}
                if(f.from==first)continue;
                var center=Ground(foot)+camera.transform.up*3f;
                return new Vector4(center.x,center.y,center.z,Mathf.Min(weight,strength));
            }
            return default;
        }

        void RegentLayer(int n,Vector3 point,Quaternion rotation,float size,float age,float alpha=1,float stretch=1)
        {
            if(age<0 || alpha<=0)return;
            var sheet=regent[n];
            var tex=SkillLibrary.Resolve(sheet.clip);
            if(!tex)return;
            float sample=Mathf.Min(sheet.cols*sheet.rows-1,age*sheet.fps);
            if(n!=3)sample=Mathf.Floor(sample);
            else
            {
                // Preserve the original 24 fps cadence with a short crossfade.
                // Long blends create two separate edges on moving sparks.
                float whole=Mathf.Floor(sample);
                sample=whole+Mathf.SmoothStep(0,1,Mathf.InverseLerp(.21f,.79f,sample-whole));
            }
            var span=new Vector2(size*stretch,size);
            if(n>=11)
            {
                Rect rect=ShadePixels[n-11];
                point+=rotation*new Vector3((rect.center.x/512f-.5f)*span.x,(.5f-rect.center.y/512f)*span.y,0);
                span=Vector2.Scale(span,rect.size/512f);
            }
            int mode=n==3?-3:n==6?-4:NativeSheet(n)?-2:-1;
            pool.Draw(point,rotation,span,new Vector4(mode,sample,sheet.cols,sheet.rows),
                new Color(1,1,1,alpha),tex,fixedOrder:RegentOrder+n,
                bladeFocus:n==2 || n==3 || n>=9?bladeFocus:default);
        }

        void DrawRegent(float now)
        {
            bladeFocus=CrossingBlades(now);
            var cam=camera.transform;
            var up=cam.up;
            foreach(var actor in shields)
            {
                float left=actor.theresis.shield.until-now;
                if(left<=0)continue;
                var center=Ground(new Vector2(actor.x,actor.z))+up*4.95f;
                float age105=8-left,sample105=Mathf.Repeat(age105,2);
#if !UNITY_EDITOR
                // Tile 0 is a faint entry, once per cast, not once per loop.
                if(snapshot.solo102?.enabled==true && age105>=2)sample105=Mathf.Max(.05f,sample105);
#endif
                if(OnScreen(center,8))RegentLayer(6,center,cam.rotation,15.25f,sample105,.93f);
            }
            for(int i=0;i<regentCount;i++)
            {
                var f=regentFx[i];
                float t=now-f.at;
                if(t<0 || now>=f.until)continue;
                if(f.stage==Stage.Aid)
                {
                    var ally=Visible(f.to);
                    if(ally?.alive==true)
                    {
                        var center=Ground(new Vector2(ally.x,ally.z))+up*3.3f;
                        if(OnScreen(center,9))RegentLayer(5,center,cam.rotation,15,t);
                    }
                    continue;
                }
                var origin=Ground(f.start);
                if(f.stage==Stage.Cut || f.stage==Stage.Contact)
                {
                    if(!OnScreen(origin,10))continue;
                    var clip=library.Lookup("theresis",f.stage==Stage.Contact?1:f.shade?2:0)?.hit;
                    if(clip==null)continue;
                    var tex=SkillLibrary.Resolve(clip);
                    if(tex)pool.Draw(origin+up*2.85f,cam.rotation,clip.span*(f.shade?.72f:.84f),
                        new Vector4(0,Mathf.Min(15,Mathf.Floor(t*24)),.04f,0),Color.white,tex);
                    continue;
                }
                var at=Ground(f.start+f.dir*Mathf.Min(t*f.speed,f.distance));
                if(f.stage==Stage.Orb)
                {
                    if(OnScreen(at,8))RegentLayer(4,at+up*3.18f,cam.rotation,15f,t);
                    continue;
                }
                if(!OnScreen(origin,12) && !OnScreen(at,18))continue;
                var axis=Quaternion.Inverse(cam.rotation)*new Vector3(f.dir.x,0,f.dir.y);
                float angle=Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg;
                bool side=Mathf.Abs(axis.x)>=Mathf.Abs(axis.y);
                int direction=side?(axis.x<0?1:0):(axis.y>0?2:3);
                bool left=axis.x<0;
                float flip=left?-1:1;
                var facing=cam.rotation*Quaternion.AngleAxis(angle,Vector3.forward);
                if(f.stage==Stage.Aim)
                {
                    var hand=origin+up*2.9f+cam.right*(flip*1.9f);
                    RegentLayer(f.shade?7:0,hand,facing,f.shade?12:10.4f,t,f.shade?.62f:1);
                    RegentLayer(f.shade?8:1,origin,f.shade?facing:cam.rotation,f.shade?14:12,t-.042f,.8f,f.shade?1:flip);
                    continue;
                }
                float opacity=Mathf.Clamp01((f.until-now)/.09f);
                if(f.shade)
                {
                    // Four separately authored directions, rotated only by
                    // the residual between the projected path and its nearest axis.
                    float baseAngle=direction==0?0:direction==1?180:direction==2?90:-90;
                    if(t<.65f)RegentLayer(direction==2?10:9,origin+up*1.85f,facing,15,t,.64f);
                    RegentLayer(11+direction,at+up*2.8f,cam.rotation*Quaternion.AngleAxis(angle-baseAngle,Vector3.forward),
                        18.7f,t,opacity*.77f);
                }
                else
                {
                    if(t<.35f)RegentLayer(2,origin+up*1.35f,cam.rotation,19.38f,t,.96f,flip);
                    // 2.5.4 q-wave has a non-central cut at (.92,.67).
                    // Project the bearing before correcting the native pivot.
                    float turn=angle-(left?180:0);
                    var rotation=cam.rotation*Quaternion.AngleAxis(turn,Vector3.forward);
                    float pitch=Mathf.Abs(Mathf.Sin(turn*Mathf.Deg2Rad));
                    float scale=5.42f;
                    var center=at+up*(1.35f+.67f*scale*(1-.36f*pitch))
                        +rotation*new Vector3(-1.92f*flip*scale*(1-.29f*pitch),.43f*scale*(1-.32f*pitch),0);
                    RegentLayer(3,center,rotation,4.4f*scale*(1-.32f*pitch),t,opacity,1.6f*flip*(1-.29f*pitch)/(1-.32f*pitch));
                }
            }
        }
    }
}
#endif
