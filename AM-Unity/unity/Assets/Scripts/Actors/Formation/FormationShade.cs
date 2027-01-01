#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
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
    internal sealed partial class SkillPresentation
    {
        // A deflected wake formed from two counter-rotating lobes. The smoky vanes
        // gather from the ground first and pass behind the silhouette at the back.
        void Cloak4(Vector3 p,float yaw,float t,float radius,float alpha,bool crown)
        {
            float e=Ease4(t*1.6f),fade=Fade4(t,.105f,.60f)*alpha;
            float r=radius*(.42f+.58f*e);
            Film4(crown?6:0,p+up124*.9f,2.35f*r,1.9f*r,.035f+.85f*t,1.06f*fade,Veil4,-t*55);
            Place4(78,p,2.5f*r,2*r,yaw*Rad2Deg+85*t,Hue4(0x2b0c25,.77f*fade),Floor4,true);
            for(int i=0;i<(crown?3:2);i++){
                float k=yaw+6.8f*t+i*(crown?2.0944f:PI);
                float rw=r*(.96f-.085f*i);
                int order=Vector3.Dot(up124,Compass4(k))>0?Veil4:Air4-7;
                Sweep4(47,p,k,3.82f,rw,2.7f,.92f+e*.36f,1.46f,0x170d1b,fade,order,-1.5f);
                Sweep4(76,p,k+.15f,3.33f,rw,1.45f,.92f+e*.23f,1.77f,0x300e28,fade,order+1,-1.77f);
                Sweep4(134,p,k+.75f,2.77f,rw*.93f,.93f,1.01f+e*.44f,1.50f,0xff224a,fade,order+2,-1.25f);
                if(rich4)Sweep4(76,p,k+.61f,1.84f,rw*1.05f,.2f,1.03f+e*.32f,1.38f,0xff6879,fade*.85f,order+3,-1.4f);
            }
            if(crown)Scatter4(151,p+up124*1.1f,1.58f,4.57f,6.2f,.48f,t,0xff4066,alpha,19,Air4+2,1.23f,1);
        }
        void Shade4(Story4 s,Vector3 p,float t,float a)
        {
            var e=s.e;int h=e.audioSlot;
            var f=Forward4(s.a,s.b);float yaw=Atan2(f.z,f.x);
            float bend=Fade4(t,.097f,.31f)*a;
            var o=s.a+up124*2.03f;var c=s.b+up124*2.1f;
            float angle=Bearing3(f);
            if(e.type=="hit"){
                if(h==3){
                    // This is a damage-over-time pulse. Reserve the full hit for the blade.
                    Place4(78,c,3.36f,3.36f,e.id*17,Hue4(0x4f0719,bend*.82f),Air4-3);
                    Place4(151,c+up124*(t*.63f),.97f,1.78f,11,Hue4(0xff1941,bend),Air4-1);
                    Scatter4(151,c,1.51f,2.59f,2.13f,.36f,t,0xff3858,a,5,Air4,.54f,.64f,e.id);
                    return;
                }
                int which=h<0?10:h==0?2:h==1?5:8;
                float k=h<0?6.5f:h==2?8.3f:7.5f;
                Place4(78,c,k*.9f,k*.92f,43*e.id%173,Hue4(0x3a0016,bend*.7f),Air4-3);
                Film4(which,c,k,k,t,1.23f*bend,Air4,angle);
                Place4(2,c,3.8f,3.3f,18,Hue4(0xf21545,bend*.55f),Air4-1);
                Scatter4(151,c,Rad4(angle),5.3f,4.26f,.51f,t,0xff284d,a,11,Air4+1,1.12f,.81f,e.id%31);
                if(t<.43f)Shine4(c,2.35f,0xff405b,Fade4(t/.43f,.12f,.32f)*a);
                return;
            }
            if(e.type=="attack"){
                bool strong=h==2;
                float sign=(e.attack188Id&1)==0?1:-1;
                Vector3 tangent=Perp4(Aim4(f));
                var start=o+f*.59f-tangent*sign*.65f;
                var tip=Vector3.Lerp(start,c+f*1.35f,Ease4(t*2.73f))+tangent*(sign*1.1f*(1-t));
                Beam4(76,start,tip,strong?2.75f:1.96f,0x240f23,bend,Air4-4,-sign*.6f,.2f);
                Beam4(34,start,tip,strong?2.38f:1.78f,0xff3c55,bend,Air4-2,-sign*.61f);
                Beam4(134,start,tip,1.82f,0xff3154,bend,Air4-1,-sign*.45f);
                Film4(strong?6:9,p+up124*1.44f,7.76f,6.34f,t,.91f*bend,Veil4,-t*80);
                return;
            }
            // Keep the heavy smoke close to the player. The receding wake marks the
            // initial point of impact even when the empowered actor moves away.
            float radius=h==0?7.2f:h==1?6.3f:9;
            var center=h==1?s.b:s.a;
            float progress=Ease4(t*(h==2?7.3f:4.1f));
            float wave=radius*(.52f+.48f*progress);
            float dust=Fade4(t*(h==2?1.97f:1.4f),.076f,.32f)*a;
            if(dust>.01f){
                Place4(78,center,2*wave,2*wave,-29*t,Hue4(0x440e27,dust),Floor4-2,true);
                for(int j=0;j<3;j++){
                    float theta=yaw+j*Tau4/3+t*3.37f;
                    Sweep4(47,center,theta,2.57f,wave*.856f,radius*.33f,.22f,.28f,0x240c20,.87f*dust,Floor4);
                    Sweep4(34,center,theta+.23f,2.11f,wave*.94f,radius*.147f,.29f,.41f,0xff2549,.79f*dust,Floor4+1);
                }
            }
            if(h==1){
                float e1=Ease4(t*2.2f);
                var tip=Vector3.Lerp(o,c+f*1.59f,e1);
                Film4(3,o,8.4f,8.4f,t,1.15f*bend,Veil4,-t*117);
                Film4(4,c,10,9,t,1.17f*bend,Veil4+1);
                Beam4(47,o-2*f,tip,5.5f,0x1c0f24,bend,Veil4+2,.43f);
                for(int j=-1;j<=1;j+=2){
                    float curve=j*2.55f*(1-e1*.58f);
                    Beam4(76,o-f,tip,1.89f,0x270d22,bend,Air4-4,curve,-.49f);
                    Beam4(34,o-f,tip,1.44f,0xff294e,bend,Air4-3,curve,.17f);
                }
                Scatter4(151,o,Rad4(angle),.7f,(c-o).magnitude+2,.39f,t,0xff3055,a,18,Air4,1,1.4f);
            }else{
                bool crown=h==2;
                Cloak4(p,yaw,t,crown?5.66f:4.32f,a,crown);
                Film4(crown?7:1,p+up124*1.1f,crown?13:10,crown?13:10,t,.91f*bend,Veil4-1,t*35);
                if(crown){
                    float rise=Ease4(t)*2.6f;
                    for(int j=-1;j<=1;j+=2){
                        var v=p+right124*j*2.64f+up124*(rise+1.64f);
                        Place4(34,v,7,5.9f,90-29*j,Hue4(0xb7143e,bend),Veil4+3);
                        Place4(78,v,7,7,-t*j*92,Hue4(0xff5266,bend),Veil4+2);
                    }
                }
            }
        }
        void ShadeAura4(Vector3 p,float now,float crown,float step)
        {
            // Both active states are sourced from visible combat buffs.
            bool high=crown>0;
            float t=Repeat((high?crown:step)*1.24f,1);
            float fade=Clamp01(Max(crown,step)*4);
            float breath=.68f+.22f*Sin(now*4);
            float radius=high?3.1f:2.77f;
            Film4(high?7:4,p+up124*1.38f,8.6f,8.6f,.33f+.15f*Sin(now*4),fade*breath*.85f,Veil4);
            Place4(78,p,7.26f,6.31f,now*11,Hue4(0x2c0b20,fade*.84f),Floor4,true);
            for(int i=0;i<2;i++){
                float yaw=PI*i+now*1.87f;
                Sweep4(76,p,yaw,2.41f,radius,1.18f,.49f,.64f,0x1f0e22,fade,Veil4,-.55f);
                Sweep4(34,p,yaw+.24f,1.93f,radius,.72f,.62f,.78f,0xea1e45,fade,Veil4+1,-.48f);
                if(high && rich4){
                    float x=(i==0?1:-1)*(2.07f+breath*.72f);
                    var v=p+right124*x+up124*(1.3f+t*2.66f);
                    Place4(151,v,.55f,.92f,0,Hue4(0xff365e,fade*Fade4(t)),Air4-3);
                }
            }
        }
    }
}
#endif
