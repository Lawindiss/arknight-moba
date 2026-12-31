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
        // Cards sample a different original discharge strip every 65 ms. Endpoints
        // are exact; the displaced middle can flutter without moving the hit.
        void Arc4(Vector3 origin,Vector3 tip,float width,float now,float a,int row,int z=Air4,bool blue=false)
        {
            if(!room4||a<=.015f)return;
            var path=tip-origin;var side=Perp4(Aim4(path));
            int seed=FloorToInt(now*15.3f)+row*29;
            float lo=.75f-.25f*((seed%4+4)%4);
            for(int i=0;i<=18;i++){
                float t=i/18f;
                float h=Sin(t*PI);
                var p=origin+t*path+side*(h*width*(Noise4(i,seed)-.5f)*.75f);
                var edge=side*width*(.50f+1.06f*h);
                NodeE(p-edge,t,lo+.006f,2,false);NodeE(p+edge,t,lo+.244f,2,i>0);
            }
            Finish4(blue?91:100,Hue4(0xffffff,a),z);
            // A 384px sheet stores four discharge masks. Preserve the source
            // detail, plus a broad, subpixel-safe filament at native game scale.
            if(!rich4 || a<.31f || path.sqrMagnitude<1.9f)return;
            Beam4(blue?90:101,origin,tip,1.71f*width,blue?0xb7f8ff:0xffc8ff,
                  a*.91f,z-1,.27f*(Noise4(seed,21)-.5f),.43f*width*(Noise4(seed,14)-.5f));
        }
        void Spark4(Vector3 p,Vector3 d,float run,float now,bool big)
        {
            var o=p-d*Max(.6f,run);
            float angle=Bearing3(d);
            float w=big?1.16f:.91f;
            Beam4(12,o,p,1.35f,0x9935ed,.96f,Air4-3);
            Arc4(o,p,.95f*w,now,.96f,0,Air4-1);
            Arc4(o,p,.81f*w,now,.85f,3,Air4,true);
            Place4(94,p,2.58f*w,2.55f*w,angle-90,Hue4(0xff91ea,.96f),Air4+1);
            Place4(2,p,3.1f*w,3.1f*w,0,Hue4(0xf45ff5,.62f),Air4+2);
            Place4(106,p,1.83f*w,1.95f*w,angle*2,Hue4(0xfffaff),Air4+3);
        }
        void Drone4(Vector3 p,float w,float now,float a,int salt,int order)
        {
            var tip=p+up124*(.19f*Sin(now*6+salt));
            float tilt=18*Sin(now*5+salt);
            Place4(94,tip,w*1.55f,w*1.55f,tilt+180,Hue4(salt==0?0xff90df:0x73bafa,a*.86f),order);
            Place4(106,tip,w,w,tilt,Hue4(0xffd6ff,a),order+1);
            Film4(salt==0?75:77,tip,w*2.67f,w*2.67f,.39f+Sin(now*3+salt)*.23f,a,order+2,tilt);
        }
        void Voltage4(Story4 s,Vector3 p,float t,float a)
        {
            var e=s.e;
            float now=e.time+t*s.span,k=Fade4(t,.064f,.37f)*a;
            int slot=e.audioSlot;
            if(e.type=="attack"){
                var d=Forward4(s.a,s.b);
                var c=p+up124*2.28f+d*1.48f;
                Film4(65,c,6,6,t,k,Air4);
                Film4(66,c,5.62f,5.62f,t,k,Air4);
                return;
            }
            if(e.type=="hit"){
                var c=s.b+up124*2;
                float w=slot==2?6.1f:4.99f;
                Film4(slot==0?78:slot==2?72:66,c,w*1.32f,w*1.32f,t,k*1.2f,Air4);
                var glow=slot==2?0xbb84ff:0xff80df;
                if(slot==1){
                    Film4(78,c,4.89f,4.89f,t,k*1.31f,Air4-1);
                    // Discharge from the closest of the existing three orbiters.
                    // The victim endpoint stays fixed on the hit even if it moves.
                    int idx=0;float nearest=float.PositiveInfinity,orbit=0;
                    if(snapshot.solo102?.fields!=null)foreach(var channel in snapshot.solo102.fields){
                        if(channel!=null && channel.glow && channel.owner==e.from && channel.eLeft>0){
                            orbit=Clamp(channel.width,0,48)*.84f;break;
                        }
                    }
                    var launch=p+up124*1.9f;
                    for(int i=0;orbit>0 && i<3;i++){
                        var dir=Polar257(now*1.84f+Tau4*i/3);
                        var cur=Ground257(p,dir.x*orbit,dir.z*orbit)+up124*(.98f+.45f*Sin(3*now+i*2.31f));
                        var pin=p+Compass4(e.time*1.84f+Tau4*i/3)*orbit;
                        float dist=(pin-s.b).sqrMagnitude;
                        if(dist<nearest){launch=cur;idx=i;nearest=dist;}
                    }
                    Arc4(launch,c,1.24f,now,k,e.id,Air4-3,idx==1);
                    Place4(106,launch,1.63f,1.63f,now*58,Hue4(0xfff7ff,.89f*k),Air4-2);
                }
                if(slot==2){
                    // Each off-lane victim owns its own strike. No beam across fog.
                    var src=c+up124*5.77f+right124*(Noise4(e.id,17)-.5f)*3.62f;
                    Beam4(12,src,c,2.07f,0x7e4fff,k*.78f,Air4-1);
                    Film4(78,c,5.89f,5.89f,t,k,Air4-1);
                    Place4(106,src,1.73f,2.12f,now*91,Hue4(0xf4dcff,.86f*k),Air4);
                    Arc4(src,c,1.31f,now,k,e.id,Air4);
                    Arc4(src-right124*.4f,c,.83f,now,k,e.id+7,Air4+1,true);
                    Place4(106,c,2.76f,3.15f,12*t,Hue4(0xffffff,k),Air4+2);
                }
                Place4(2,c,3.26f,3.26f,0,Hue4(glow,k*.69f),Air4-1);
                if(rich4)Scatter4(106,c,1.56f,5.9f,w*.67f,.53f,t,0xffadfb,a,8,Air4+2,.36f,.89f,e.id);
                return;
            }
            if(e.type=="skill"){
                if(slot==2){
                    Film4(71,p+up124*2.28f,11.6f,11.6f,t,k,Veil4);
                    Film4(78,p+up124*2.63f,9,9,t,k,Veil4+2);
                }else{
                    Film4(slot==0?75:76,p+up124*2.3f,9.68f,9.68f,t,k,Veil4+1);
                    Film4(slot==0?66:69,p+up124*1.95f,8.6f,8.6f,t,k,Air4-3);
                }
                Scatter4(106,p+up124,1.56f,2.9f,5.12f,.57f,t,0xd89fff,a,14,Air4,1.1f,1);
                return;
            }
            if(e.action=="ePulse"){
                float r=e.radius*(.36f+.64f*Ease4(t*1.56f));
                for(int i=0;i<3;i++){
                    float yaw=now*1.84f+Tau4*i/3;
                    var f=p+Compass4(yaw)*(e.radius*.84f)+up124*(.98f+.45f*Sin(3*now+i*2.31f));
                    Sweep4(i==1?90:101,p,yaw-.57f,1.78f,r*.93f,2.33f,.63f,.74f,0xffeaff,k,Veil4);
                    if(rich4)Arc4(f,p+up124*1.24f,1.06f,now,.85f*k,i,Air4-6,i==1);
                    Film4(i==1?77:75,f,4.21f,4.21f,.125f+.27f*t,k*1.48f,Air4-4);
                }
            }else if(e.action=="rMark"||e.action=="rPulse"){
                var dest=Visible(e.to); if(dest?.alive!=true)return;
                var c=Place124(dest);
                bool mark=e.action=="rMark";
                float r=e.radius>0?e.radius:3.5f;
                if(mark){
                    float w=r*(3.51f-1.58f*Ease4(t));
                    Place4(94,c,w,w,60-60*t,Hue4(0xff88ed,k*.94f),Floor4,true);
                    Drone4(c+up124*(5.65f+1.58f*(1-t)),1.71f,now,k,1,Air4);
                }else{
                    Film4(78,c,r*2.43f,r*2.43f,t,k*1.19f,Floor4,0,true);
                    Sweep4(101,c,2.6f*t,4.89f,r*.88f,1.59f,.4f,.51f,0xffddff,k,Veil4,1.28f);
                }
            }
        }
        void OrbitGlow4(Vector3 p,Unit u,float now)
        {
            bool global=u.power4>0;
            float k=Clamp01((global?u.power4:u.pulse4)*5)*(u.id==viewer?.97f:.72f);
            if(global){
                Film4(71,p+up124*2.52f,10,10,.3f+.16f*Sin(now*4),k,Veil4);
                Place4(94,p,6.85f,6.85f,now*52,Hue4(0xe599ff,k),Floor4,true);
                for(int i=0;i<2;i++){
                    var tip=p+up124*(4.19f+i*.59f)+right124*(i==0?3.43f:-3.43f);
                    Drone4(tip,1.76f,now,k,i,Air4);
                    Arc4(tip,p+up124*2,.84f,now,k*.74f,i,Veil4+2,i==0);
                }
            }else{
                int row=FloorToInt(now*9f)%6;
                int frame=row==0?7:row==1?8:row==2?10:row==3?11:row==4?14:15;
                Film4(76,p+up124*1.57f,8.76f,8.76f,(frame+.5f)/16f,k*.88f,Veil4);
            }
        }
    }
}
#endif
