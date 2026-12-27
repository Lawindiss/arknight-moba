#if UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        readonly Dictionary<string,AutumnEffects> native19=new Dictionary<string,AutumnEffects>(4);
        AutumnEffects fog20;

        void PrepareNative19(string hero)
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-legacyTrio18")>=0)return;
            var clips=new AutumnEffects(autumnParent,"SkillFX/Native19/"+hero);
            if(clips.Available)native19.Add(hero,clips);
            else clips.Dispose();
            if(hero=="crownslayer" && clips.Available &&
                Array.IndexOf(Environment.GetCommandLineArgs(),"-legacyFog19")<0)
            {
                var fog=new AutumnEffects(autumnParent,"SkillFX/Native19/Fog20");
                if(fog.Available)
                {
                    native19.Add("crosly_skill_03_range",fog);
                    fog20=fog;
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
                case "hellagur-dash":case "hellagur-windup":return .42f;
                case "hellagur-slashA":case "hellagur-slashB":return .27f;
                case "hellagur-guard":case "hellagur-block":return .54f;
                case "chongyue-punch":case "chongyue-lift":case "chongyue-grab":return .37f;
                case "chongyue-slam":case "chongyue-sealburst":case "chongyue-finish":return .55f;
                case "crownslayer-ready":case "crownslayer-land":case "crownslayer-smoke":return .56f;
                case "crownslayer-cut":case "crownslayer-leap":case "crownslayer-dash":return .48f;
                case "crownslayer-explode":return .74f;
                default:return 0;
            }
        }
        static bool Retain19(string name) =>
            Guide19(name)>0 || name=="hellagur-crescent" || name=="chongyue-seal" || name=="chongyue-mark" ||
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
                        Emit("helage_attack_01_hit",pos,facing,simple?2.9f:3.32f,t*.36f,.98f);break;
                    case "chongyue":
                        Emit(simple?"chyue_attack_hit_01":"chyue_skill_01_hit_01",pos,facing,simple?3.45f:2.83f,t*.31f);break;
                    case "crownslayer":
                        string hit=simple?"crosly_attack_01_hit":e.audioSlot==2?(odd?"crosly_skill_03_hit":"crosly_skill_03_hit_02"):"crosly_skill_01_hit";
                        Emit(hit,pos,facing,simple?2.56f:3.32f,t*.35f);
                        if(fog20!=null && e.audioSlot==2)
                        {
                            // Offset the afterimage along the hit, below the foreground slash.
                            string echo=odd?"crosly_skill_03_hit_echo":"crosly_skill_03_hit_02_echo";
                            fog20.Draw(echo,e.id,pos+facing*Vector3.right*1.1f,facing,Vector3.one*3.21f,
                                .012f+t*.32f,t,fade*(quiet?.48f:1));
                        }
                        break;
                }
                return;
            }
            if(e.type=="attack")
            {
                float l=Mathf.Clamp(length,2.1f,7f);
                var at=origin+direction*(l*(.48f+.13f*t));
                switch(e.hero)
                {
                    case "hellagur":
                        Emit("helage_attack_01_start",at+up*.95f,facing,Mathf.Max(2.95f,l*.61f),.08f+t*.29f);break;
                    case "chongyue":
                        Emit(odd?"chyue_attack_start_a":"chyue_attack_start_b",at+up*.44f,facing,Mathf.Max(4.24f,l*.94f),t*.38f);break;
                    case "crownslayer":
                        Emit(odd?"crosly_attack_a_start":"crosly_attack_b_start",at+up*.48f,facing,Mathf.Max(3.04f,l*.77f),t*.31f);break;
                }
                return;
            }
            var mid=origin+direction*(length*.5f);
            switch(b.sheet.name)
            {
                case "hellagur-dash":
                    Emit("helage_skill_01_start",origin+direction*(length*(.25f+.48f*Mathf.SmoothStep(0,1,t))),facing,3.9f,.08f+t*.37f);break;
                case "hellagur-guard":
                    Emit("helage_skill_02_start",origin+up*1.8f,cam.rotation,3.38f,age);break;
                case "hellagur-block":
                    Emit("helage_skill_02_hit",origin+up*1.9f,facing,2.65f,age);
                    Emit("helage_skill_02_hit_02",origin+up*2.23f,facing,4.5f,t*.39f);break;
                case "hellagur-windup":
                    Emit("helage_skill_03_buff",origin+up*1.7f,facing,3.94f,t*.72f+.11f);break;
                case "hellagur-slashA":case "hellagur-slashB":
                    // Original blade lies in the ground XZ plane. Its sweep is
                    // slightly offset either side of the actual attack line.
                    float size=Mathf.Clamp(length/4.35f,1.1f,3.1f);
                    float side=(e.index&1)==0?1:-1;
                    fade*=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,.69f,t));
                    clips.Draw("helage_skill_03_range",e.id,mid-direction*(size*.55f)+ground*Vector3.forward*(.36f*size)+up*1.02f,
                        ground*Quaternion.Euler(side*9,side*9,0),new Vector3(size,size*.74f,size*.61f),t*.44f+.012f,t,fade*(quiet?.38f:.84f));break;
                case "chongyue-punch":
                    Emit("chyue_skill_01_start_01",origin-direction*1.25f,facing,5.2f,t*.42f);break;
                case "chongyue-lift":
                    Emit("chyue_skill_02_start_01",mid+up*(t*2.4f),facing,4.92f,t*.58f);break;
                case "chongyue-grab":
                    Emit("chyue_skill_03_start_01",mid+up*.45f,facing,Mathf.Clamp(length*.74f,3.8f,6.2f),t*.4f);break;
                case "chongyue-slam":
                    if(e.action=="drop")
                    {
                        Emit("chyue_skill_02_range_02",origin,ground,1.68f,t*.74f);
                        Emit("chyue_buff_01_hit",origin+up*.22f,ground*Horizontal,6.6f,t*.65f,.94f);
                    }
                    else Emit("chyue_skill_03_hit_01",origin+up*.92f,facing,2.39f,t*.58f);
                    break;
                case "chongyue-sealburst":
                    Emit("chyue_skill_03_buff",origin,cam.rotation,3.9f,t*.7f+.13f);
                    Emit("chyue_buff_01_hit",origin+up*2.27f,facing,5.24f,t*.53f);break;
                case "chongyue-finish":
                    Emit("chyue_skill_03_start_05",origin+direction*2.22f,facing,3.38f,t*.46f+.18f);break;
                case "crownslayer-ready":
                    Emit("crosly_skill_01_buff",origin,cam.rotation,4,t*.74f+.17f);break;
                case "crownslayer-cut":case "crownslayer-dash":
                    Emit(odd?"crosly_skill_01_a_start":"crosly_skill_01_b_start",mid+direction*((t-.5f)*length*.26f),facing,
                         Mathf.Clamp(length*.56f,3.6f,5.6f),age);break;
                case "crownslayer-leap":
                    Emit("crosly_skill_02_birth_start",origin+direction*(t*length*.6f),facing,2.69f,.074f+t*.58f);break;
                case "crownslayer-land":
                    Emit("crosly_skill_02_end_hit",origin,cam.rotation,2.55f,.098f+t*.63f);break;
                case "crownslayer-smoke":
                    if(fog20==null)Emit("crosly_skill_03_birth_start",origin,cam.rotation,3.62f,t*.8f+.12f);
                    else if(e.action=="smoke")
                        fog20.Draw("crosly_skill_03_birth_start",e.id,origin,cam.rotation,
                            Vector3.one*4.15f,t*.72f+.024f,t,fade);
                    else
                        fog20.Draw("crosly_skill_03_buff",e.id,origin+cam.right*1.77f,
                            cam.rotation,Vector3.one*4.55f,age,t,fade);
                    break;
                case "crownslayer-explode":
                    if(fog20==null)Emit("crosly_skill_03_end_start",origin+up*.91f,cam.rotation,5.76f,age);
                    else fog20.Draw("crosly_skill_03_end_start",e.id,origin+up*.91f,cam.rotation,
                        Vector3.one*5.76f,age+.012f,t,fade);
                    break;
            }
        }
    }
}
#endif
