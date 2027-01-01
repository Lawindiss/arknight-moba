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
        // Broken brush tips are built on the actual attack path, with a tidal
        // inner edge and a ground wash. No second point target on a hidden unit.
        void Brush4(Vector3 p,Vector3 d,float run,float now,bool strong)
        {
            float angle=Bearing3(d);
            float wiggle=.5f*Sin(now*19);
            float w=strong?1.34f:1;
            Vector3 a=p-d*Max(1,run);
            Beam4(76,a,p,2.06f*w,0x07191c,1,Air4-4,wiggle,-.3f);
            Beam4(76,a,p,1.24f*w,0x008878,.9f,Air4-3,wiggle+.21f,.17f);
            Beam4(79,a,p,.82f*w,0x72ffe4,.95f,Air4-2,wiggle+.32f,.21f);
            Place4(78,p,3.84f*w,3.44f*w,117*now,Hue4(0x031c25,.94f),Air4-2);
            Place4(68,p,2.49f*w,2.07f*w,angle,Hue4(0x30dec3),Air4);
            Place4(81,p-d*.37f,2.1f*w,3.04f*w,angle-90,Hue4(0x5cffc6,.91f),Air4+1);
            Place4(67,p,1.22f*w,1.84f*w,angle,Hue4(0xbbfff2),Air4+2);
        }
        void Blossom4(Vector3 p,float radius,float t,float a,bool wave)
        {
            float k=Fade4(t,.09f,.51f)*a;
            float r=radius*(.27f+.73f*Ease4(t*1.65f));
            Place4(78,p,r*2.71f,r*2.64f,t*53,Hue4(0x130f1a,.95f*k),Floor4,true);
            Film4(wave?50:42,p,2.28f*r,2.28f*r,t,k,Floor4+1,0,true);
            for(int i=0;i<2;i++){
                float z=PI*i+4.51f*t;
                int order=Vector3.Dot(up124,Compass4(z))<0?Air4-5:Veil4;
                Sweep4(76,p,z,3.94f,r*.84f,2.67f,.83f,1.62f,0x07151d,k,order,-1.67f);
                Sweep4(76,p,z+.35f,3.02f,r*.84f,.58f,1.2f,1.5f,0x09d3b9,k,order+1,-1.76f);
                Sweep4(79,p,z+.78f,2.52f,r*.91f,.85f,1.21f,1.72f,0x99ffe4,k,order+2,-1.39f);
            }
            Scatter4(68,p+up124*.98f,PI*.5f,4.77f,r*1.31f,.78f,t,0x142126,a,14,Air4+2,2.78f,1.18f);
            Scatter4(68,p+up124*.67f,PI*.5f,4.36f,r*1.11f,.54f,t,0x1ad8b3,a,9,Air4+3,1.76f,1.07f);
        }
        void Wash4(Story4 s,Vector3 p,float t,float a)
        {
            var e=s.e;int slot=e.audioSlot;
            float k=Fade4(t,.09f,.41f)*a;
            if(e.type=="hit"){
                float turn=Bearing3(s.b-s.a);
                var c=s.b+up124*1.72f;
                Place4(78,c,6.6f,5.96f,turn+t*61,Hue4(0x0a2025,k),Air4-1);
                Film4(55,c,6.4f,6.4f,t,k,Air4,turn);
                Place4(79,c,4.75f,4.22f,turn+6,Hue4(0x83ffed,k),Air4+1);
                if(slot<0)Film4(54,s.b,8.43f,7.88f,t,k,Floor4,turn,true);
                Scatter4(68,c,Rad4(turn),4.77f,3.84f,.66f,t,0x03191e,a,9,Air4+2,1.08f,.86f,e.id);
                return;
            }
            if(e.type=="attack"){
                var f=Forward4(s.a,s.b);
                var m=p+f*1.7f+up124*2.38f;
                float yaw=Atan2(f.z,f.x)+t*2;
                Sweep4(76,p,yaw-1,2.93f,3.02f,1.87f,1.36f,1.65f,0x072229,k);
                Film4(41,m,7.44f,6.82f,t,k,Air4+1,Bearing3(f));
                return;
            }
            if(e.type=="dusk1517"){
                if(e.action=="qHit")Blossom4(s.b,e.radius,t,a,false);
                if(e.action=="eHit"){
                    Blossom4(s.b,e.radius,t,a,true);
                    var c=s.b+up124*(1.65f+Ease4(t)*1.43f);
                    Film4(46,c,10.11f,10.11f,t,k*1.22f,Air4,0);
                    for(int i=-1;i<=1;i+=2){
                        var tip=c+right124*2.29f*i+up124*(2+1.44f*t);
                        Beam4(76,s.b,tip,2.42f,0x112124,k,Veil4+1,i*1.57f,-i*.46f);
                        Beam4(76,s.b,tip,1.06f,0x59efd0,k,Veil4+2,i*1.76f,-i*.46f);
                    }
                }
                return;
            }
            if(slot==1){
                if(t>.53f)return;
                float u=t/.53f;
                Film4(45,s.b,13.52f,12.6f,u,a,Floor4,0,true);
                Film4(52,s.b,14.17f,14.17f,u,Fade4(u)*a*.78f,Floor4-1,0,true);
                Film4(43,s.a+up124*2,9,9,u,a,Veil4,47);
                return;
            }
            if(slot==0){
                Film4(41,p+up124*2,11.44f,10.46f,t,k*1.15f,Veil4);
                Film4(43,p+up124*1.74f,8.36f,8.36f,t,k,Veil4+1,t*60);
                Place4(71,p,7.27f,7.27f,t*155,Hue4(0x35e4c5,k),Floor4,true);
            }else{
                Blossom4(p,5.83f,t,a,true);
                float lift=Ease4(t*1.95f);
                Film4(59,p+up124*(1.1f+1.6f*lift),11.1f+4.2f*lift,9.21f+4.67f*lift,t,k*1.12f,Veil4,48-125*lift);
                // Sparkling change in the ink, well behind the actor and blade.
                if(rich4){
                    Scatter4(79,p+up124*2.67f,1.19f,3.28f,7.04f,1.35f,t,0x10262e,.82f*a,8,Veil4+2,2.8f,1.5f,e.id);
                    Sweep4(76,p,1.87f+3.08f*lift,2.61f,5.83f,1.88f,1.93f,3.16f,0x066a68,.79f*k,Veil4+3,-1.14f);
                }
                for(int j=-1;j<=1;j+=2){
                    var cloud=p+right124*(j*3.8f*Ease4(t))+up124*(2.28f+1.44f*t);
                    Place4(82,cloud,5.6f,2.4f,j*17,Hue4(0x25ac99,.68f*k),Veil4+1);
                }
            }
        }
        void WashAura4(Vector3 p,float now,float left)
        {
            float w=now*1.49f;
            float k=.78f*Clamp01(left*4);
            Film4(49,p,8.4f,8.4f,.4f,k,Floor4,w*20,true);
            Place4(71,p,6.74f,6.74f,w*20,Hue4(0x35c6b2,.44f*k),Floor4+1,true);
            for(int j=0;j<2;j++){
                float f=PI*j+w;var tip=p+Compass4(f)*3.53f+up124*(1.06f+.49f*Cos(f*3));
                Sweep4(76,p,f-.84f,1.98f,3.43f,.83f,.57f,.87f,0x092228,k,Veil4);
                Film4(61,tip,4.9f,4.9f,.36f,k,Veil4+1,Deg4(Compass4(f)));
                Place4(68,tip,.79f,.67f,w*60,Hue4(0x3effd8,k),Air4);
            }
        }
    }
}
#endif
