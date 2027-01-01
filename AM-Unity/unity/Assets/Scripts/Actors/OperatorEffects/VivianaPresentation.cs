using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public partial class Viviana { public int life; public float shield,shieldRemaining,eRemaining,enlightenedRemaining; }
    public partial class Charge { public string target; public float min,max,elapsed; public bool hold,releaseQueued; }
    public partial class Snapshot { public WorldEffect[] vivianaProjectiles196; }

    // The web client combines original particle groups with thin ground rings and
    // additive spheres. The atlas carries independent premultiplied RGB and coverage.
    sealed class VivianaPresentation : IDisposable
    {
        [Serializable] class Clip { public string name; public float duration,span; [NonSerialized] public Texture2D texture; }
        [Serializable] class Index { public Clip[] entries; }
        struct Burst { public CombatEvent evt; public Vector3 source,impact; public string victimId; }
        readonly Dictionary<string,Clip> clips = new Dictionary<string,Clip>();
        readonly List<Burst> bursts = new List<Burst>();
        readonly List<SkillBoundary> rings=new List<SkillBoundary>();
        int usedRings;
        readonly List<SkillBoundary> charges=new List<SkillBoundary>();
        readonly HashSet<int> ids = new HashSet<int>();
        readonly Camera camera;
        readonly BattleEffectPool pool;
        const string Path = "VivianaFX/";

        readonly Func<float,float,float> height;
        public VivianaPresentation(Transform parent, Camera camera, Func<float,float,float> height) { pool=new BattleEffectPool(parent,"Viviana effect"); this.camera=camera; this.height=height; }

        void Load()
        {
            if (clips.Count > 0) return;
            var data = Resources.Load<TextAsset>(Path+"index");
            foreach (var clip in JsonUtility.FromJson<Index>(data.text).entries) clips.Add(clip.name,clip);
        }

        void Particles(string name,Vector3 point,float age,float scale=1,bool loop=false)
        {
            Load();
            var clip=clips[name];
            if (age<0 || !loop && age>=clip.duration) return;
            if (clip.texture==null) clip.texture=Resources.Load<Texture2D>(Path+name);
            if (clip.texture==null) return;
            float normalized=age/clip.duration;
            int frame=Mathf.Min(15,(int)((loop?Mathf.Repeat(normalized,1):normalized)*16));
            pool.Draw(point,camera.transform.rotation,clip.span*scale,new Vector4(0,frame,0,0),Color.white,clip.texture);
        }

        static Color Shade(int rgb,float alpha) =>
            new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,alpha);
        Vector3 Point(float x,float z)=>new Vector3(x,height(x,z),z);
        Vector3 Point(Unit u)=>Point(u.x,u.z);
        static Unit Find(Unit[] units,string id)
        {
            if (!string.IsNullOrEmpty(id)) foreach (var u in units) if (u.id==id) return u;
            return null;
        }
        void Ring(Vector3 point,float radius,float width,Color color,float angle=0,bool arc=false)
        {
            if(usedRings==rings.Count)rings.Add(new SkillBoundary(ring:true));
            rings[usedRings++].DrawRing(pool,point,radius,angle,new Vector4(1,width/radius,arc?1:0,0),color,height);
        }
        void Orb(Vector3 point,float height,float radius,int rgb,float alpha)=>
            pool.Draw(point+Vector3.up*height,camera.transform.rotation,2*radius,new Vector4(2,0,0,0),Shade(rgb,alpha));

        void Play(Burst burst,float age,Unit[] units)
        {
            var e=burst.evt;
            var p=burst.source;
            var at=Point(e.x,e.z);
            switch(e.phase)
            {
                case "qCast": Particles("vvana_skill_01_L_start_01",p,age); break;
                case "qHit":
                    Particles(e.final?"vvana_skill_01_L_hit_02":"vvana_skill_01_L_start_02",p,age,e.final?1.2f:1);
                    if(age<.28f)
                    {
                        float radius=Mathf.Clamp(e.radius==0?8:e.radius,1,12);
                        Ring(p,radius,.065f,Shade(e.final?0xffefd2:0xcfc2ef,(e.final?.38f:.2f)*(1-age/.28f)),
                            Mathf.Atan2(e.dirZ,e.dirX),true);
                    }
                    break;
                case "eCast": Particles("vvana_skill_02_start_01",at,age); break;
                case "eAttack":
                    Particles("vvana_skill_02_start_02",p,age);
                    if(Find(units,burst.victimId)!=null)
                        Particles("vvana_skill_02_hit_01",burst.impact,age);
                    break;
                case "rRelease": Particles("vvana_skill_03_L_start_03",p,age); break;
                case "rImpact":
                    float range=Mathf.Clamp(e.aoeRadius,4,7);
                    Particles("vvana_skill_03_L_hit_01",at,age,range/4);
                    Particles("vvana_skill_03_L_hit_02",at,age,range/4);
                    if(age<.42f) Ring(at,range,.1f,Shade(0xefd6aa,.38f*(1-age/.42f)));
                    break;
                case "shieldStart": Particles("vvana_buff_01",p,age); break;
            }
        }

        public void Sync(Snapshot view,string team)
        {
            if(!string.IsNullOrEmpty(view.winner)){Reset();return;}
            usedRings=0;
            pool.Begin();
            foreach(var e in view.events??Array.Empty<CombatEvent>())
            {
                float age=view.time-e.time;
                if(e.type!="viviana196" || age<0 || age>.75f || ids.Contains(e.id)) continue;
                var u=Find(view.units,e.from);
                if(u?.hero!="viviana" || u.viviana196==null || u.viviana196.life!=e.life) continue;
                Unit target=null;
                foreach(var id in e.hitTargets??Array.Empty<string>()) if((target=Find(view.units,id))!=null) break;
                ids.Add(e.id);
                bursts.Add(new Burst {evt=e,source=Point(u),victimId=target?.id,impact=target==null?default:Point(target)});
            }
            for(int i=bursts.Count-1;i>=0;i--)
            {
                var b=bursts[i];
                float age=view.time-b.evt.time;
                if(age<0 || age>=.9f || Find(view.units,b.evt.from)?.viviana196?.life!=b.evt.life)
                {
                    ids.Remove(b.evt.id); bursts.RemoveAt(i); continue;
                }
                Play(b,age,view.units);
            }
            int charging=0;
            foreach(var u in view.units)
            {
                var state=u.viviana196;
                if(!u.alive || u.hero!="viviana" || state==null) continue;
                var p=Point(u);
                var charge=state.rCharge;
                if(charge!=null && charge.serial>0)
                {
                    Particles("vvana_skill_01_L_buff",p,charge.elapsed,.65f,true);
                    var target=Find(view.units,charge.target);
                    if(target!=null && target.alive)
                    {
                        float range=4+3*Mathf.InverseLerp(charge.min,charge.max,charge.elapsed);
                        if(charging==charges.Count)charges.Add(new SkillBoundary(charge:true));
                        charges[charging++].Draw(pool,Point(target),range,height,u.team,team);
                    }
                }
                if(state.eRemaining>0) Particles("vvana_skill_02_buff_01",p,view.time,1,true);
                if(state.enlightenedRemaining>0) Particles("vvana_skill_03_S_buff_02",p,view.time,1,true);
                if(state.shield>0 && state.shieldRemaining>0)
                {
                    Particles("vvana_buff_01",p,view.time,1,true); Orb(p,3.7f,2.7f,0xf2dfb7,.10f);
                }
            }
            foreach(var shot in view.vivianaProjectiles196??Array.Empty<WorldEffect>())
            {
                var p=Point(shot.x,shot.z);
                Particles("vvana_skill_01_L_buff",p,view.time,.35f,true);
                Orb(p,3.3f,.65f,0xffe7b7,.7f); Orb(p,3.3f,1.2f,0xdab6ed,.15f);
            }
            pool.End();
        }

        public void Reset()
        {
            ids.Clear(); bursts.Clear();
            pool.Reset();
        }
        public void Dispose()
        {
            pool.Dispose();
            foreach(var edge in charges)edge.Dispose();
            charges.Clear();
            foreach(var ring in rings)ring.Dispose();
            rings.Clear();
        }
    }
}
