#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using System;
using System.Collections.Generic;

namespace AshLan
{
    // The scene owns the pool. Advance from public match time, including
    // scrubbing and stalled network frames. Never play from wall-clock time.
    internal sealed class AutumnEffects : IDisposable
    {
        sealed class Instance
        {
            internal Transform root;
            internal Renderer[] renderers;
            internal ParticleSystem[] systems;
            internal int id,stamp;
            internal float age=-1;
        }
        readonly Dictionary<string,List<Instance>> pools=new Dictionary<string,List<Instance>>();
        readonly List<Instance> live=new List<Instance>();
        readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
        readonly Transform parent;
        readonly GameObject template;
        int stamp;
        static readonly int Fade=Shader.PropertyToID("_Fade"),Phase=Shader.PropertyToID("_Phase");
        internal bool Available=>template!=null;
        // A/B switch limited to the Windows presentation layer.
        internal static readonly bool PrimeEnabled=Array.IndexOf(Environment.GetCommandLineArgs(),"-coldNative21")<0;
        static readonly bool LegacyTrio=Array.IndexOf(Environment.GetCommandLineArgs(),"-legacyTrio18")>=0;
        static readonly bool LegacyFog=Array.IndexOf(Environment.GetCommandLineArgs(),"-legacyFog19")>=0;
        static readonly bool LegacyAutumn=Array.IndexOf(Environment.GetCommandLineArgs(),"-legacyQiubai17")>=0;

        // Use the same public roster and outstanding requests as the operator art.
        // No actor, emitter or live effect is created during this asynchronous read.
        internal static void QueueArt(string hero,List<ResourceRequest> assets)
        {
            if(!PrimeEnabled || !SkillPresentation.FourOperator(hero))return;
            if(hero=="qiubai")
            {
                if(!LegacyAutumn)assets.Add(Resources.LoadAsync<GameObject>("SkillFX/Qiubai18/Qiubai"));
                return;
            }
            if(LegacyTrio)return;
            assets.Add(Resources.LoadAsync<GameObject>("SkillFX/Native19/"+hero));
            if(hero=="crownslayer" && !LegacyFog)
                assets.Add(Resources.LoadAsync<GameObject>("SkillFX/Native19/Fog20"));
        }

        public AutumnEffects(Transform parent,string path="SkillFX/Qiubai18/Qiubai")
        {
            this.parent=parent;
            template=Resources.Load<GameObject>(path);
            if(!template)return;
            foreach(Transform item in template.transform)
            {
                var list=new List<Instance>(4);
                pools.Add(item.name,list);
                list.Add(Create(item));
            }
        }
        Instance Create(Transform source)
        {
            var tr=UnityEngine.Object.Instantiate(source,parent,false);
            tr.name=source.name;
            tr.gameObject.SetActive(false);
            var fx=new Instance{root=tr,systems=tr.GetComponentsInChildren<ParticleSystem>(true),renderers=tr.GetComponentsInChildren<Renderer>(true)};
            return fx;
        }
        public void Begin(){stamp++;}
        public void Draw(string name,int id,Vector3 position,Quaternion rotation,Vector3 size,float seconds,float phase,float fade,int order=0)
        {
            if(fade<=.002f || !pools.TryGetValue(name,out var list))return;
            Instance fx=null;
            foreach(var row in list)
            {
                if(row.age<0){if(fx==null)fx=row;continue;}
                if(row.id==id){fx=row;break;}
            }
            if(fx==null)
            {
                if(list.Count>=16)return;
                list.Add(fx=Create(template.transform.Find(name)));
            }
            var tr=fx.root;
            tr.SetPositionAndRotation(position,rotation);
            tr.localScale=size;
            bool start=fx.age<0;
            if(start)
            {
                fx.id=id;
                live.Add(fx);
                tr.gameObject.SetActive(true);
            }
            fx.stamp=stamp;
            properties.SetFloat(Phase,phase);
            properties.SetFloat(Fade,fade);
            foreach(var renderer in fx.renderers)
            {
                renderer.SetPropertyBlock(properties);
                if(order!=0)renderer.sortingOrder=order;
            }
            bool restart=start || seconds<fx.age;
            float step=restart?Mathf.Max(.001f,seconds):seconds-fx.age;
            if(step>0)
                for(int n=0;n<fx.systems.Length;n++)
                {
                    var ps=fx.systems[n];
                    if(restart)
                    {
                        // A pooled or rewound emitter can still hold particles after Simulate.
                        // Stop only this emitter. Each child has its own seed and timeline.
                        ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                        ps.randomSeed=unchecked((uint)(123457+id*173+n*977))|1U;
                    }
                    // Children have their own source time and deterministic seed.
                    ps.Simulate(step,false,restart,false);
                }
            fx.age=seconds;
        }
        public void End(bool clear=false)
        {
            for(int i=live.Count-1;i>=0;i--)
            {
                var row=live[i];
                if(!clear && row.stamp==stamp)continue;
                // On scene teardown Unity may destroy the child before LanClient.
                // Retire the live entry even if its native object is already gone.
                if(row.root)row.root.gameObject.SetActive(false);
                row.age=-1;
                live.RemoveAt(i);
            }
        }
        public void Dispose()
        {
            End(true);
            foreach(var list in pools.Values)foreach(var fx in list)
                if(fx.root)UnityEngine.Object.Destroy(fx.root.gameObject);
            pools.Clear();
        }
    }

    internal sealed partial class SkillPresentation
    {
        Transform autumnParent;
        AutumnEffects autumn;
        bool NativeAutumn=>autumn!=null && autumn.Available;
        void PrepareAutumn()
        {
            if(autumn==null && Array.IndexOf(Environment.GetCommandLineArgs(),"-legacyQiubai17")<0)
                autumn=new AutumnEffects(autumnParent);
        }

        void DrawAutumn(FourStroke b,float t)
        {
            var e=b.source;
            var origin=Ground(b.anchor);
            float angle=Mathf.Atan2(b.axis.y,b.axis.x)*Mathf.Rad2Deg;
            var turn=Quaternion.AngleAxis(-angle,Vector3.up)*Horizontal;
            var axis=new Vector3(b.axis.x,0,b.axis.y);
            var cam=camera.transform;
            var facing=cam.rotation*Quaternion.AngleAxis(Mathf.Atan2(Vector3.Dot(axis,cam.up),Vector3.Dot(axis,cam.right))*Mathf.Rad2Deg,Vector3.forward);
            float age=t*b.duration;
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.58f,1,t));
            float dist=b.sheet.length*b.scale;
            void Play(string name,Vector3 at,Quaternion direction,float scale,float seconds,float opacity=1)
            {
                autumn.Draw(name,e.id,at,direction,Vector3.one*scale,seconds,t,fade*opacity);
            }
            void Blade(float width,float opacity)
            {
                var span=dist*(.92f+.08f*Mathf.Min(1,t*5));
                autumn.Draw("sword",e.id,origin+axis*(span*.5f)+cam.up*b.lift,
                    turn*Quaternion.Euler(0,0,-90),new Vector3(width/.196f,span/.612f,1),age,t,
                    opacity*fade,8095);
            }
            if(b.contact)
            {
                bool basic=e.audioSlot<0;
                Play(basic?"qiubai_attack_hit_01":"qiubai_skill_03_hit_01",origin+cam.up*2.27f,
                    facing,basic?2.45f:2.84f,age*1.3f,fourCount>10 && e.from!=viewer && e.to!=viewer?.42f:.84f);
                return;
            }
            if(e.type=="attack")
            {
                bool close=dist<=5;
                string group=close?((e.id&1)==0?"qiubai_attack_combat_b_start_01":"qiubai_attack_combat_a_start_01"):"qiubai_attack_start_01";
                float length=Mathf.Clamp(dist,3,8);
                if(close && (e.id&1)!=0)
                    Play(group,origin+axis*(length*.72f)+cam.up*1.86f,facing,length*.31f,t*.24f+.012f);
                else Play(group,origin+axis*(length*.40f)+cam.up*.29f,facing,length*.77f,t*.84f+.026f);
                if(!close)Blade(.64f,.48f);
                return;
            }
            if(e.action=="sheath" || e.action=="snow")
            {
                bool final=e.action=="snow";
                Play("qiubai_skill_01_buff_boom",origin+cam.up*(final?.18f:1.32f),turn,final?4.42f:1.88f,t*.62f,.94f);
                if(final)Play("qiubai_skill_03_start_01",origin-cam.up*1.8f,facing,6.7f,t*.82f);
                return;
            }
            if(e.slot==2)
            {
                Play("qiubai_skill_03_start_01",origin-axis*1.1f-cam.up*.9f,facing,5.62f,t*.85f);
                return;
            }
            bool dash=e.slot==1;
            float scale=dist/7.6f;
            // The original local root is offset 2.5 units along +X.
            var center=origin+axis*(dist*.5f-scale*2.50f);
            string ground=dash?"qiubai_skill_02_start_01":"qiubai_skill_02_start_02";
            autumn.Draw(ground,e.id,center,turn,new Vector3(scale,Mathf.Min(1.48f,scale),1),age,t,fade*(dash?.86f:.55f));
            Blade(dash?2.48f:2.98f,1);
            if(dash)Play("qiubai_buff_01_hit",origin+cam.up*3.25f,facing,3.5f,age*.73f,.86f);
        }
        void AutumnAura(Unit hero,Vector3 p,float now,float elapsed)
        {
            int id=hero.id.GetHashCode();
            float age=Mathf.Max(0,10f-hero.op250.activeR+elapsed);
            float fade=Mathf.Clamp01((hero.op250.activeR-elapsed)*4);
            autumn.Draw("orbit",id,p,Quaternion.AngleAxis(-now*62,Vector3.up)*Horizontal,Vector3.one*4.27f,age,age*.4f,fade*.95f,-16998);
            autumn.Draw("qiubai_skill_03_buff_01",id,p,camera.transform.rotation,Vector3.one*4.4f,age,age*.25f,fade);
        }
    }
}
#endif

