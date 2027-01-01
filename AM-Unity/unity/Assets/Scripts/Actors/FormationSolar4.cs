#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static AshLan.Ink124;
using Cue=AshLan.SkillEventRouter.Cue;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        // Draw4 runs before BlendActor and DrawPose. Sample the same cursors by
        // value, including the distance-driven walk, without advancing either.
        internal bool NearlAnchor258(Unit u,out Vector3 feet,out Vector3 guard,out Vector3 tip,out int order)
        {
            feet=guard=tip=default;order=0;
            if(!offlinePresentation257 || u.id==null || u.hexMirror206 || !actors.TryGetValue(u.id,out var a)
                || a.art!="nearl2" || a.unit?.nearlLight258!=true || !a.root || !a.root.activeSelf
                || !a.image || !a.image.enabled || !a.unit.alive)return false;
            var path=a.path;
            feet=a.blendDuration>0?path.Sample(lastAnimatedElapsed+firstFrame):a.root.transform.position;
            string key=ActionKey257(a);
            if(key==null || !idles257.TryGetValue(key,out var clip) || clip==null || a.idle257==null)return true;
            var stride=a.stride;
            float phase=a.pose.row==1 && a.walkDistance>0 ? stride.Sample(feet,a.walkDistance,true) :
                a.pose.At(Mathf.Min(lastAnimatedElapsed,.15f));
            int frame=Mathf.Clamp(Mathf.FloorToInt(phase*clip.frames),0,clip.frames-1);
            // The first four vertices in these five tracks are the lit weapon
            // quad in Idle local space, two at the pommel and two at the tip.
            int first=clip.poses[frame]+2;
            float scale=clip.unit*a.baseScale.x*.5f;
            float side=a.image.flipX?-scale:scale;
            Vector3 Edge(int j)=>new Vector3(
                (unchecked((short)Short257(clip.bytes,j))+unchecked((short)Short257(clip.bytes,j+4)))*side,
                (unchecked((short)Short257(clip.bytes,j+2))+unchecked((short)Short257(clip.bytes,j+6)))*scale,0);
            var rotation=a.root.transform.rotation;
            var pommel=feet+rotation*Edge(first);
            tip=feet+rotation*Edge(first+8);
            guard=Vector3.Lerp(pommel,tip,.625f);
            order=a.sortOrder;
            return true;
        }
    }
    internal sealed partial class SkillPresentation
    {
        void SunAura258(Unit u,float now)
        {
            if(bladeField257D==null || !bladeField257D.NearlAnchor258(u,out var feet,out var guard,out var tip,out int order))return;
            // nearl2_skill_01_buff. Anchor the existing strip to the actor, not
            // the cast origin. Crossfade neighbouring cells including 15 -> 0.
            var p=feet+up124*1.98f;
            float f=Repeat(now/1.45f,1f)*16f;
            int cell=FloorToInt(f);
            float t=rich4 && cards4+8<budget4 ? f-cell : 0f;
            Film4(119,p,9.2f,9.2f,cell/16f,1.45f*(1f-t),Veil4);
            if(t>0)Film4(119,p,9.2f,9.2f,((cell+1)&15)/16f,1.45f*t,Veil4);
            if(order==0 || !room4)return;
            var axis=tip-guard;
            float length=axis.magnitude,angle=Bearing3(axis);
            float pulse=.5f+.5f*Cos(Tau4*now/1.45f);
            // Keep the opaque weapon and grip clear. Warm spill sits behind
            // the actual blade. Only the glass glint passes over its edge.
            Place4(2,guard+axis*.40f,1.96f*length,.62f*length,angle,Hue4(0xffae29,.42f+.14f*pulse),order-2);
            if(!rich4)return;
            Place4(2,guard,.84f*length,.84f*length,0,Hue4(0xff9a24,.45f),order-2);
            float r=Repeat(now/1.45f+.25f,1f);
            Place4(159,guard+axis*r,1.44f,1.12f,angle,Hue4(0xffffcc,.93f*Sin(r*PI)),order+1);
        }
        void DawnDust4(Vector3 p,float r,float t,float a)
        {
            float k=Fade4(t,.056f,.41f)*a;
            // Downward radial flare, staggered chunks that land on the battlefield.
            for(int i=0;i<7;i++){
                float u=Clamp01(t*1.37f-.15f*Noise4(i,31));
                float theta=Tau4*i/7,scale=.4f+.65f*Noise4(i,86);
                Vector3 dir=Compass4(theta);
                var spot=p+dir*(r*(.28f+.72f*Ease4(u)));
                var c=spot+Vector3.up*(12.5f*scale*u*(1-u));
                Place4(164,c,.98f*scale,.84f*scale,360*u*scale+61*i,Hue4(0xf4be77,k),Vector3.Dot(dir,up124)>0?Veil4:Air4-3);
            }
            Scatter4(159,p+up124*.5f,PI*.5f,4.33f,r*1.38f,.69f,t,0xffffbd,a,14,Air4+2,2.61f,1);
            Film4(125,p+up124*1.35f,r*2.1f,r*2.1f,t,k,Air4-1);
        }
        void Sunlance4(Story4 s,Vector3 p,float t,float a)
        {
            var e=s.e;int slot=e.audioSlot;
            Vector3 d=Forward4(s.a,s.b),n=Perp4(Aim4(d));
            float w=Atan2(d.z,d.x),angle=Bearing3(d);
            float k=Fade4(t,.064f,.44f)*a;
            var o=s.a+up124*1.98f;var c=s.b+up124*1.96f;
            if(e.type=="attack"){
                Film4(116,o+d*1.18f,7.15f,7.15f,t,k,Air4,angle);
                // The thrust reaches the target at +0.25s. Keep a short aftertrail
                // across the impact, then retract toward the point, never the caster.
                float f=Clamp01(t/.74f);
                var stem=o+d*1.04f-up124*.71f;
                if(f<1){
                    float z=Clamp01(t/.52f),trail=Clamp01((t-.4f)/.34f),energy=k*(1-trail);
                    var tip=Vector3.Lerp(stem,c,.22f+.78f*SmoothStep(0,1,z));
                    var tail=Vector3.Lerp(stem,c,trail*trail);
                    if(rich4 && z<.89f){
                        var flat=Vector3.Dot(d,right124)>=0?right124:-right124;
                        float bend=.78f*Ease4(z*1.36f);
                        var edge=stem+flat*(3.17f-1.42f*bend)-up124*(.32f+2.81f*bend);
                        Beam4(134,stem,edge,1.98f,0xffc75b,energy*(1-z),Air4-1,.37f);
                    }
                    Beam4(158,tail,tip,1.95f,0xffad30,energy,Air4-1,.17f);
                    Beam4(52,tail,tip+d*.65f,.69f,0xffffd1,energy,Air4);
                    if(rich4)Beam4(134,tail-up124*.27f,tip,2.19f,0xffc759,.89f*energy,Air4-2,-.31f);
                    Place4(158,tip,3.68f,1.14f,angle,Hue4(0xffefae,energy),Air4);
                    Place4(159,tip,2.48f,2.55f,angle,Hue4(0xffffca,energy),Air4+1);
                }
                return;
            }
            if(e.type=="hit"){
                Film4(slot<0?117:122,c,7.8f,7.8f,t,1.28f*k,Air4);
                if(slot<0){
                    var at=c-d*.22f;
                    Place4(159,at,3.7f*(1-t),4.02f*(1-t),angle,Hue4(0xffffe2,k),Air4+1);
                    Place4(137,at,3.85f,4.37f,angle+24,Hue4(0xffeb96,.91f*k),Air4);
                    Place4(2,at,4.4f,4,0,Hue4(0xffc243,.44f*k),Air4-1);
                }
                if(slot==0){
                    Beam4(158,o,c+d*1.68f,2.74f,0xffae32,k,Air4-2);
                    Beam4(52,o,c+d*2.47f,1.03f,0xffffc7,k,Air4);
                }
                Scatter4(159,c,Rad4(angle),5.2f,4.2f,.63f,t,0xffe572,a,10,Air4,1.22f,1,e.id);
                Shine4(c,3.28f,0xffca3b,k);
                return;
            }
            if(e.type=="operator167"&&e.action=="rArrival"){
                float vk=Fade4(t,.057f,.25f)*a;
                float rise=Ease4(t*1.56f);
                var at=s.b;
                Film4(127,at+up124*1.84f,15.27f,12.33f,t,k*1.36f,Veil4);
                var head=at+up124*17.32f-right124*1.5f;
                Beam4(12,at,head,5.75f,0xffb135,.59f*vk,Veil4);
                Beam4(158,head,at,4.34f,0xffec98,vk,Veil4+1);
                Beam4(52,head,at,1.79f,0xfff9dc,vk,Veil4+2);
                float r=2.21f+4.27f*rise;
                Place4(66,at,r*2,r*2,13,Hue4(0xffd54d,k),Floor4,true);
                Place4(165,at,r*2.4f,r*2.4f,30*t,Hue4(0xffb22d,k),Floor4+1,true);
                for(int j=0;j<3;j++){
                    float z=j*Tau4/3+.75f;
                    Sweep4(134,at,z+.74f*t,1.98f,r*.85f,1.68f,.82f,1.06f,0xffd37d,k,Veil4);
                }
                DawnDust4(at,5.61f,t,a);
                return;
            }
            if(e.type=="operator167"&&e.action=="sunBorn"){
                float r=Min(e.radius,9.2f)*(.14f+.86f*Ease4(t*1.51f));
                Film4(123,s.b+up124*1.98f,15,12.86f,t,k,Veil4);
                Place4(165,s.b,r*2,r*2,t*57,Hue4(0xffcf5e,k),Floor4,true);
                if(rich4){
                    float b=k*Clamp01((.86f-t)*3);
                    Film4(125,s.b+up124*.57f,r*2.08f,r*1.66f,t,b,Veil4);
                    for(int i=0;i<6;i++){
                        var q=s.b+Compass4(i*Tau4/6+.39f)*(r*.71f);
                        float len=(2.72f+2.56f*Noise4(i,61))*(.56f+.44f*Sin(PI*t));
                        var pin=q+Vector3.up*len;
                        Place4(159,pin,1.14f,1.39f,20+i*60,Hue4(0xffeda1,.9f*b),Veil4+1);
                        Beam4(52,q,pin,.58f,0xffdd7d,.87f*b,Veil4);
                    }
                }
                for(int j=0;j<3;j++){
                    float z=j*Tau4/3+1.54f*t;
                    Sweep4(134,s.b,z,1.86f,r*.79f,1.56f,.44f,1.28f,0xffdb71,k,Veil4);
                }
                return;
            }
            if(e.type!="skill")return;
            if(slot==0){
                Film4(118,o+d*1.49f,10.47f,9.6f,t,k*1.34f,Air4-3,angle);
                if(Visible(e.from)?.nearlLight258!=true)Film4(119,o,7.3f,7.27f,t,k,Veil4);
                // The blade opens into the actual quarter-sector at the first contact.
                float sweep=Ease4(t*4.35f),extent=.22f+1.35f*sweep;
                float theta=w-.785f+.5f*extent,r=3.51f+4.62f*sweep;
                Sweep4(134,s.a,theta,extent,r,2.37f,1.38f,1.44f,0xffc031,k,Air4-2);
                Sweep4(133,s.a,theta,extent,r+.21f,1.55f,1.49f,1.41f,0xffffbb,k,Air4-1);
                Sweep4(158,s.a,theta,extent,r*.63f,5.25f,.25f,.35f,0xff9e18,k*.72f,Floor4);
            }else if(slot==1){
                Film4(120,p+up124*2.43f,10.56f,10.56f,t,k,Veil4);
                Place4(159,p+up124*(2+4*Ease4(t)),4,6,0,Hue4(0xffde68,k),Veil4+3);
                Scatter4(159,p,1.57f,2.91f,5.7f,.63f,t,0xffd462,a,11,Air4,1.61f,1);
            }else{
                Film4(127,p+up124*(1.94f+t*3),10.21f,12,t,k,Veil4);
                Place4(160,p,6.87f,6.87f,-t*110,Hue4(0xffda74,k),Floor4,true);
            }
        }
    }
}
#endif
