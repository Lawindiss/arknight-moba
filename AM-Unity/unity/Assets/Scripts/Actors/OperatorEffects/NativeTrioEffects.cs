#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        readonly Dictionary<string,AutumnEffects> native19=new Dictionary<string,AutumnEffects>(4);
        AutumnEffects fog20;
        Texture2D smokeRim, fistRing;

        void PrepareNative19(string hero)
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-legacyTrio18")>=0)return;
            var clips=new AutumnEffects(autumnParent,"SkillFX/Native19/"+hero);
            if(clips.Available)native19.Add(hero,clips);
            else clips.Dispose();
            if(hero=="chongyue" && clips.Available)
                fistRing=Resources.Load<Texture2D>("SkillFX/Native19/char_chyue_huan");
            if(hero=="crownslayer" && clips.Available &&
                Array.IndexOf(Environment.GetCommandLineArgs(),"-legacyFog19")<0)
            {
                var fog=new AutumnEffects(autumnParent,"SkillFX/Native19/Fog20");
                if(fog.Available)
                {
                    native19.Add("crosly_skill_03_range",fog);
                    fog20=fog;
                    smokeRim=Resources.Load<Texture2D>("SkillFX/Native19/crosly_06");
                }
                else fog.Dispose();
            }
        }

        // Retain the MOBA-only travel telegraph and state. Bursts and melee
        // contacts are single-sourced. They never write back to simulation.
        static float Guide19(string clip)
        {
            switch(clip)
            {
                // These are supplementary terrain silhouettes. Swings, hit sparks,
                // smoke and the actual sweep all come from the actor's own clips.
                case "hellagur-dash":return .19f;
                case "hellagur-windup":return .34f;
                case "hellagur-guard":return .21f;
                case "chongyue-lift":case "chongyue-grab":return .16f;
                case "chongyue-slam":case "chongyue-sealburst":return .21f;
                case "crownslayer-cut":case "crownslayer-leap":case "crownslayer-dash":return .22f;
                case "crownslayer-land":return .18f;
                case "crownslayer-explode":return .33f;
                default:return 0;
            }
        }
        static bool Retain19(string name) =>
            Guide19(name)>0 || name=="crownslayer-smoke" || name=="hellagur-crescent" || name=="chongyue-seal" || name=="chongyue-mark" ||
            name=="crownslayer-stock" || name=="crownslayer-veil" || name=="crownslayer-fog" || name=="crownslayer-wisp"
            || name.StartsWith("crownslayer-crosly_",StringComparison.Ordinal) || name.StartsWith("chongyue-chyue_",StringComparison.Ordinal);

        void DrawNative19(AutumnEffects clips,FourStroke b,float t)
        {
            var e=b.source;
            var origin=Ground(b.anchor);
            var direction=new Vector3(b.axis.x,0,b.axis.y);
            var cam=camera.transform;
            var ground=Quaternion.AngleAxis(-Mathf.Atan2(b.axis.y,b.axis.x)*Mathf.Rad2Deg,Vector3.up);
            // Attack prefabs contain a positive Y shoulder offset. Mirror
            // local X on leftward strikes without turning their offset upside down.
            float x=Vector3.Dot(direction,cam.right),y=Vector3.Dot(direction,cam.up);
            float mirror=x<0?-1f:1f;
            var facing=cam.rotation*Quaternion.AngleAxis(Mathf.Atan2(y*mirror,x*mirror)*Mathf.Rad2Deg,Vector3.forward);
            if(x<0)facing*=Quaternion.AngleAxis(180f,Vector3.up);
            var up=cam.up;
            // Rotate the authored swipe around its centre, not the feet.
            var liftDelta=up-facing*Vector3.up;
            float age=t*b.duration;
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.5f,1,t));
            float length=b.sheet.length*b.scale;
            bool odd=(e.id&1)!=0;
            bool quiet=fourCount>10 && e.from!=viewer && e.to!=viewer;
            void Emit(string name,Vector3 p,Quaternion q,float scale,float time,float strength=1f)
            {
                if(q==facing)
                {
                    float shoulder=0;
                    switch(name)
                    {
                        case "helage_attack_01_start": case "helage_skill_01_start":shoulder=.51f;break;
                        case "chyue_attack_start_a":case "chyue_attack_start_b":case "chyue_skill_03_start_01":shoulder=.4f;break;
                        case "chyue_skill_01_start_01":case "chyue_skill_02_start_01":shoulder=.5f;break;
                        case "crosly_attack_a_start":case "crosly_skill_01_a_start":shoulder=.69f;break;
                        case "crosly_attack_b_start":case "crosly_skill_01_b_start":shoulder=.51f;break;
                    }
                    p+=liftDelta*(scale*shoulder);
                }
                clips.Draw(name,e.id,p,q,Vector3.one*scale,time+.012f,t,fade*strength*(quiet?.58f:1));
            }
            if(b.contact)
            {
                bool simple=e.audioSlot<0;
                var pos=origin+up*2.24f;
                switch(e.hero)
                {
                    case "hellagur":
                        Emit("helage_attack_01_hit",pos,facing,simple?3.24f:3.94f,t*.33f,.98f);break;
                    case "chongyue":
                        // A throw has its own heavy impact. The generic fist on top
                        // of the slam used to start a second burst at another point.
                        if(!simple && e.audioSlot==2)
                            Emit("chyue_skill_03_hit_01",pos,facing,3.24f,t*.39f);
                        else Emit(simple?"chyue_attack_hit_01":"chyue_skill_01_hit_01",pos,facing,simple?3.78f:3.46f,t*.34f);
                        break;
                    case "crownslayer":
                        string hit=simple?"crosly_attack_01_hit":e.audioSlot==2?(odd?"crosly_skill_03_hit":"crosly_skill_03_hit_02"):"crosly_skill_01_hit";
                        Emit(hit,pos,facing,simple?2.94f:e.audioSlot==2?4.06f:3.54f,t*.32f);
                        if(e.audioSlot==2 && t>.23f && !quiet)
                        {
                            // Second edge of the same strike, not another damage event.
                            var recoil=facing*Quaternion.AngleAxis(48,Vector3.forward);
                            Emit(odd?"crosly_skill_03_hit_02":"crosly_skill_03_hit",
                                pos,recoil,4.09f,(t-.23f)*.235f,.95f);
                        }
                        if(fog20!=null && e.audioSlot==2)
                        {
                            // Offset the afterimage along the hit, below the foreground slash.
                            string echo=odd?"crosly_skill_03_hit_echo":"crosly_skill_03_hit_02_echo";
                            fog20.Draw(echo,e.id,pos+facing*Vector3.right*(1.21f+t*1.65f),facing,Vector3.one*4.02f,
                                .012f+t*.32f,t,fade*(quiet?.48f:1));
                        }
                        break;
                }
                return;
            }
            if(e.type=="attack")
            {
                float l=Mathf.Clamp(length,1.75f,7f);
                float swing=Mathf.SmoothStep(0,1,Mathf.Clamp01(t*1.75f));
                var at=origin+direction*(l*(.31f+.31f*swing));
                switch(e.hero)
                {
                    case "hellagur":
                        Emit("helage_attack_01_start",at+up*.69f,facing,Mathf.Max(3.48f,l*.73f),.045f+t*.34f);break;
                    case "chongyue":
                        Emit(odd?"chyue_attack_start_a":"chyue_attack_start_b",at+up*.27f,facing,Mathf.Max(4.7f,l*1.06f),.024f+t*.38f);break;
                    case "crownslayer":
                        Emit(odd?"crosly_attack_a_start":"crosly_attack_b_start",at+up*.31f,facing,Mathf.Max(3.51f,l*.89f),.023f+t*.34f);break;
                }
                return;
            }
            var mid=origin+direction*(length*.5f);
            switch(b.sheet.name)
            {
                case "hellagur-dash":
                {
                    // Follow the dash clock rather than crossing the target after the stop.
                    float progress=Mathf.Clamp01(age/Mathf.Max(.12f,e.duration));
                    var path=origin+direction*Mathf.Min(length*.91f,length*progress+.55f);
                    Emit("helage_skill_01_start",path+up*.19f,facing,4.23f,.043f+t*.45f);
                    break;
                }
                case "hellagur-guard":
                    Emit("helage_skill_02_start",origin+up*2.03f,cam.rotation,4.25f,age);break;
                case "hellagur-block":
                    Emit("helage_skill_02_hit",origin+up*2.08f,facing,3.52f,age);
                    Emit("helage_skill_02_hit_02",origin+up*2.14f,facing,5.25f,t*.41f);break;
                case "hellagur-windup":
                    Emit("helage_skill_03_buff",origin+up*1.91f,facing,4.6f,t*.72f+.06f);break;
                case "hellagur-slashA":case "hellagur-slashB":
                {
                    // Alternate the actual UV sweep around the strike axis. The
                    // previous arc is already fading when the next hit arrives.
                    float size=Mathf.Clamp(length/4.35f,1.1f,3.1f);
                    float side=(e.index&1)==0?1:-1;
                    float u=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.155f));
                    float visibility=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.118f,.204f,age));
                    var pivot=mid-direction*(size*.54f)+ground*Vector3.forward*(side*.31f*size)+up*1.14f;
                    clips.Draw("helage_skill_03_range",e.id,pivot,
                        ground*Quaternion.Euler(6,side*Mathf.Lerp(-13,9,u),0),
                        new Vector3(size,size*.86f,side*size*.72f),.022f+age*1.48f,t,
                        visibility*(quiet?.55f:1));
                    break;
                }
                case "chongyue-punch":
                    Emit("chyue_skill_01_start_01",origin-direction*(1.62f-.95f*Mathf.SmoothStep(0,1,t*2)),
                        facing,5.87f,.028f+t*.42f);break;
                case "chongyue-lift":
                {
                    float lift=Mathf.SmoothStep(0,1,age/.35f);
                    Emit("chyue_skill_02_start_01",mid+up*(lift*2.12f-.45f),facing,5.67f,t*.59f,
                        1-Mathf.SmoothStep(0,1,(age-.32f)/.13f));break;
                }
                case "chongyue-grab":
                    if(e.action=="grab")
                    {
                        float u=Mathf.SmoothStep(0,1,age/.3f);
                        Emit("chyue_skill_03_start_01",origin+direction*length*(.2f+.51f*u)+up*.36f,
                            facing,Mathf.Clamp(length*.94f,4.75f,6.9f),t*.46f,
                            1-Mathf.SmoothStep(0,1,(age-.22f)/.10f));
                    }
                    else Emit("chyue_skill_03_buff",origin,cam.rotation,4.6f,age+.13f,
                        1-Mathf.SmoothStep(0,1,(age-.24f)/.12f));
                    break;
                case "chongyue-slam":
                    if(fistRing)
                    {
                        float wave=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.33f));
                        float radius=(e.action=="drop"?8.7f:11.4f)*(.28f+.72f*wave);
                        var turn=Quaternion.AngleAxis(wave*107,Vector3.up)*Horizontal;
                        pool.Draw(origin,turn,Vector2.one*radius,new Vector4(21,0,0,0),
                            new Color(1,.91f,.78f,(1-wave*wave)*(quiet?.48f:.99f)),
                            fistRing,fixedOrder:-16984);
                    }
                    if(e.action=="drop")
                    {
                        Emit("chyue_skill_02_range_02",origin,ground,2.1f,t*.69f);
                        Emit("chyue_buff_01_hit",origin+up*.19f,ground*Horizontal,7.8f,t*.52f);
                    }
                    else
                    {
                        // The character comes to rest at the throw endpoint.
                        // Keep the seal on terrain. Only a confirmed hit emits the impact.
                        Emit("chyue_buff_01_hit",origin+up*.14f,ground*Horizontal,8.65f,t*.54f);
                        Emit("chyue_skill_03_start_05",origin+up*.43f,facing,3.45f,t*.46f+.14f);
                    }
                    break;
                case "chongyue-sealburst":
                    Emit("chyue_skill_03_buff",origin,cam.rotation,3.9f,t*.7f+.13f);
                    Emit("chyue_buff_01_hit",origin+up*2.27f,facing,5.24f,t*.53f);break;
                case "chongyue-finish":
                    Emit("chyue_skill_03_start_05",origin+direction*2.22f,facing,3.38f,t*.46f+.18f);break;
                case "crownslayer-ready":
                    Emit("crosly_skill_01_buff",origin,cam.rotation,4.8f,t*.67f+.12f);break;
                case "crownslayer-cut":case "crownslayer-dash":
                    Emit(odd?"crosly_skill_01_a_start":"crosly_skill_01_b_start",mid+direction*((Mathf.SmoothStep(0,1,t*2.6f)-.5f)*length*.37f),facing,
                         Mathf.Clamp(length*.58f,4.25f,5.85f),age+.027f);break;
                case "crownslayer-leap":
                    Emit("crosly_skill_02_birth_start",origin+direction*(Mathf.Clamp01(age/Mathf.Max(.12f,e.duration))*length*.17f),facing,3.18f,.056f+t*.56f);break;
                case "crownslayer-land":
                    Emit("crosly_skill_02_end_hit",origin,cam.rotation,3.23f,.044f+t*.65f);break;
                case "crownslayer-smoke":
                    if(fog20==null)Emit("crosly_skill_03_birth_start",origin,cam.rotation,3.62f,t*.8f+.12f);
                    else if(e.action=="smoke")
                        fog20.Draw("crosly_skill_03_birth_start",e.id,origin,cam.rotation,
                            Vector3.one*5.32f,t*.72f+.024f,t,fade);
                    else
                        fog20.Draw("crosly_skill_03_buff",e.id,origin+cam.right*(1.77f*mirror),
                            cam.rotation,Vector3.one*4.55f,age,t,fade);
                    break;
                case "crownslayer-explode":
                    if(smokeRim && age<.31f)
                    {
                        // A recast winds the public smoke motif inwards. The
                        // damaging area ends immediately, so leave no solid rim.
                        float fall=Mathf.SmoothStep(0,1,age/.31f);
                        pool.Draw(origin,Quaternion.AngleAxis(63*fall,Vector3.up)*Horizontal,
                            Vector2.one*(19-13*fall),new Vector4(21,0,0,0),
                            new Color(1,.91f,.88f,.57f*(1-fall)),smokeRim,fixedOrder:-16989);
                    }
                    if(fog20==null)Emit("crosly_skill_03_end_start",origin+up*.91f,cam.rotation,5.76f,age);
                    else fog20.Draw("crosly_skill_03_end_start",e.id,origin+up*.91f,cam.rotation,
                        Vector3.one*7.13f,age+.012f,t,fade);
                    break;
            }
        }
    }
}
#endif
