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
        // Sample the opaque core of the gold foil for a shaded, rounded cartridge.
        // Two loaded shells correspond to the actual +2 charge on this kit.
        void Brass4(Vector3 p,float scale,float angle,float fade)
        {
            var axis=Screen4(angle);
            var n=Perp4(axis);
            for(int layer=0;layer<3;layer++){
                float w=scale*(layer==0?1:layer==1?.84f:.26f);
                Vector3 root=p+(layer==2?n*.14f*scale:Vector3.zero);
                for(int i=0;i<=10;i++){
                    float t=i*.1f,x=(t-.5f)*scale*1.89f;
                    float h=i==0||i==10?.122f:i>=8?.26f:.35f;
                    if(i==1)h=.41f;
                    if(layer==0)h+=.064f;
                    var c=root+axis*x;
                    NodeE(c-n*h*w,.39f+.24f*t,.48f,2,false);
                    NodeE(c+n*h*w,.39f+.24f*t,.53f,2,i>0);
                }
                Finish4(205,Hue4(layer==0?0x452021:layer==1?0xfcb457:0xfffdd8,fade),Air4+layer);
            }
            Cell4(p+axis*(.37f*scale),axis,n,.36f*scale,.69f*scale,.46f,.46f,.1f,.1f);
            Cell4(p-axis*(.56f*scale),axis,n,.13f*scale,.69f*scale,.46f,.46f,.1f,.1f);
            Finish4(54,Hue4(0x71302b,fade),Air4+3);
            Place4(152,p-axis*.74f*scale,1.34f*scale,1.47f*scale,angle*Rad2Deg,Hue4(0xfffbc5,fade),Air4+4);
        }
        void Cartridge4(Vector3 p,int count,float t,float a,bool load)
        {
            for(int j=0;j<count;j++){
                float q=load?(t-j*.235f)*1.43f:t;if(q<0||q>=1)continue;
                float f=Fade4(q,.106f,.84f)*a;
                float k=load?1-Pow(q,2.58f):Ease4(q);
                float phase=load?(j==0?-1:1):-1;
                var m=p+right124*(phase*k*(load?2.94f:3.41f))+up124*(load?(.52f*phase+1.7f*Sin(q*PI))*k:q*6.24f-q*q*7.26f);
                float rot=load?(.16f+phase*k*(.64f+q*4.74f)):q*6;
                Brass4(m,load?1.15f:.68f,rot,f);
                if(load){
                    Place4(2,m,3.26f,3.26f,0,Hue4(0xff831c,.49f*f),Air4-3);
                    Beam4(176,m+right124*phase*1.91f*k,m,.75f,0xf79d55,f,Air4-2);
                    if(q>.66f)Shine4(p,3.3f,0xffc352,Fade4((q-.66f)/.34f)*a);
                }
            }
        }
        void Engine4(Story4 s,Vector3 p,float t,float a)
        {
            var e=s.e;
            int slot=e.audioSlot;
            bool last=slot==2;
            Vector3 d=Forward4(s.a,s.b),v=Aim4(d),n=Perp4(v);
            float angle=Bearing3(d),k=Fade4(t,.065f,.41f)*a;
            Vector3 c=s.b+up124*1.82f;
            if(e.type=="hit"){
                float w=slot<0?6.33f:last?7.73f:6.93f;
                int idx=slot<0?138:last?144:142;
                Film4(idx,c,w,w,t,k,Air4+1,angle);
                if(slot>=0)Film4(last?132:131,c,w,w,t,k,Air4-1,angle);
                Film4(133,c+up124*t*1.7f,w,w,t,.77f*k,Veil4);
                Tile4(170,c,w*.89f,w*.89f,0,Min(15,(int)(t*16)),4,4,Hue4(0xffc786,.93f*k),Air4);
                Shine4(c,3.46f,0xffac56,k);
                Scatter4(176,c,Rad4(angle),3.44f,4.54f,.35f,t,0xffb35a,a,12,Air4+2,1.5f,2.45f,e.id);
                return;
            }
            if(e.type=="attack"){
                var muzzle=Vector3.Lerp(s.a,s.b,.66f)+up124*1.69f;
                Film4(137,muzzle,9.46f,6.76f,t,k,Air4,angle);
                Beam4(171,muzzle-d*1.86f,c,3.45f,0xff863e,k,Air4-1);
                Beam4(176,muzzle-d*2.1f,c+d*1.47f,3.03f,0xffeb91,k);
                Cartridge4(p+up124*2.19f,1,t,a,false);
                return;
            }
            if(e.type=="skill"){
                if(slot==0){
                    Film4(140,p+up124*1.66f,8,9.4f,t,k,Air4-1);
                    for(int j=0;j<2;j++){
                        float w=PI*j+t*4.12f;
                        Sweep4(43,p,w,2.72f,3.18f,1.15f,.55f+t*.67f,.93f,0x94d1fb,k,Veil4);
                    }
                    Cartridge4(p+up124*1.56f,2,t,a,true);
                }else{
                    Film4(last?139:141,p+d*1.43f+up124*1.74f,12.58f,8,t,k,Air4-3,angle);
                    Tile4(174,p+up124*(.9f+t),5.7f,5.7f,0,Min(35,(int)(t*36)),6,6,Hue4(0xffdcbd,k),Veil4);
                }
                return;
            }
            if(e.action=="reloadEnd"){
                Film4(143,p+up124*1.74f,7.93f,7.93f,t,k,Veil4);
                Shine4(p+up124*1.57f,3.43f,0xfcb73e,k);
            }
            if(e.action=="dashStart"){
                float travel=t*s.span-e.windup;
                if(travel<0){
                    var at=p+up124*1.74f;
                    float size=2-2.47f*travel;
                    Place4(2,at,size,size,0,Hue4(0xff982a,k),Air4);
                    Scatter4(176,at,Rad4(angle+180),2.53f,4.71f,.47f,t*2.4f,0xffd482,a,9);
                    return;
                }
                // Trail ends at the last actually reached point. A wall shortens it.
                float passed=Min(last?10:6,Vector3.Distance(s.a,p));
                var m=p+up124*1.15f;
                if(passed>.1f){
                    var origin=m-d*passed;
                    Beam4(47,origin,m,last?4:2.44f,0x614943,k,Veil4-2,.13f,.18f);
                    Film4(133,origin,7,7,t,k,Veil4);
                    Beam4(43,origin,m,2.45f,0xf69433,k,Air4-5);
                    for(int j=-1;j<=1;j+=2){
                        var tail=origin+j*n*1.27f;
                        Beam4(175,tail,m,1.21f,0xc3eeff,k,Air4-2,.24f,j*.29f);
                    }
                }
                Film4(last?139:141,m+d*1.67f,11.92f,8.6f,t,k,Air4,angle);
                Place4(171,m+d*2.18f,2.3f,4.13f,angle+180,Hue4(0xffc888,k),Air4);
            }
            if(e.action=="dashEnd"){
                Film4(133,p+up124*t*2.44f,8,8,t,k,Veil4);
                if(last){
                    Tile4(170,p+up124,7,7,0,Min(15,(int)(16*t)),4,4,Hue4(0xffdeaa,k),Air4-4);
                    Scatter4(176,p,PI*.5f,4.65f,4.4f,.47f,t,0xffc25a,a,14,Air4+2,1.35f);
                }
            }
        }
    }
}
#endif
