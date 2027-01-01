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
        void Gilt4(Vector3 p,float angle,float w,float h,float a,int order=Air4)
        {
            Place4(56,p,w*1.48f,h*1.46f,angle,Hue4(0xff9b14,.58f*a),order);
            Place4(205,p,w,h,angle,Hue4(0xffc448,a),order+1);
            Place4(54,p,w*.83f,h*.91f,angle,Hue4(0x181319,a),order+2);
            if(rich4)Place4(203,p,w*.57f,h*.47f,angle,Hue4(0xffdc94,a),order+3);
        }
        void Obsidian4(Story4 s,Vector3 p,float t,float a)
        {
            var e=s.e;float k=Fade4(t,.06f,.44f)*a;
            Vector3 d=Forward4(s.a,s.b),v=Aim4(d),n=Perp4(v);
            float angle=Bearing3(d),yaw=Atan2(d.z,d.x);
            var o=s.a+up124*1.87f;var c=s.b+up124*2;
            if(e.type=="attack"){
                float q=Ease4(t*2.29f);
                var tip=Vector3.Lerp(o,c+d*.91f,q);
                Beam4(76,o,tip,1.89f,0x1b100f,k,Air4-2,.32f);
                Beam4(43,o,tip,1.27f,0xff9c11,k,Air4-1,.35f);
                Film4(31,tip-d*1.47f,7.12f,5.42f,t,k*1.35f,Air4,angle);
                return;
            }
            if(e.type=="hit"){
                bool heavy=e.audioSlot==2;
                Film4(heavy?37:e.audioSlot==1?36:32,c,heavy?8.46f:5.33f,heavy?7.12f:4.92f,t,k*1.19f,Air4,angle);
                var ang=Rad4(angle);
                if(heavy)Gilt4(c,angle-38+t*10,1.73f*(1-t),5.62f*(1-.63f*t),k);
                Scatter4(205,c,ang,5.68f,heavy?5.6f:3.63f,.55f,t,0xffca68,a,heavy?16:8,Air4+3,1.34f,.64f,e.id);
                if(t<.63f)Shine4(c,3.6f,0xffb82e,k*(1-t/.63f));
                return;
            }
            if(e.phase=="qReady"){
                Film4(26,p+up124*1.96f,8.8f,8.8f,t,k,Veil4);
                Place4(57,p,8,4,15,Hue4(0xffac46,k),Floor4,true);
            }
            if(e.phase=="qSweep"){
                float arc=Rad4(e.angle),q=Ease4(t*1.78f);
                float theta=yaw-(1-q)*arc*.65f;
                float r=e.range*(.3f+.68f*Ease4(t*1.47f));
                Sweep4(76,s.a,theta,arc*q,r,4.37f,1.04f,1.57f,0x1c1520,k,Air4-5,-2.93f);
                Sweep4(43,s.a,theta,arc*q,r,3.5f,1.26f,1.53f,0xffae38,k,Air4-3,-2.93f);
                Sweep4(134,s.a,theta,arc*q,r,2.89f,1.42f,1.53f,0xffdf94,k,Air4-1,-2.93f);
                Film4(26,s.a+d*3.67f+up124*1.3f,13.36f,10.15f,t,k,Veil4,angle);
                for(int i=-1;i<=1;i++){
                    Vector3 dir=Compass4(yaw+.6f*i);
                    var tip=o+dir*r;
                    Beam4(53,o+dir*1.5f,tip,1.49f,0xffb83b,k,Veil4,.1f);
                    Gilt4(tip,Bearing3(dir)-90,.98f,3.65f,k);
                }
            }
            if(e.phase=="eDash"){
                Film4(27,(o+c)*.5f,13.54f,8,t,k*1.22f,Veil4,angle);
                Beam4(47,o,c,5.8f,0x341a12,k,Veil4+1,.26f,.47f);
                Beam4(43,o,c,3.52f,0xffae29,k,Air4-6);
                Scatter4(205,c,Rad4(angle+180),1.76f,5.6f,.59f,t,0xffda70,a,14);
            }
            if(e.phase=="eSlash"){
                float u=(t-e.index*.113f)*1.4f;if(u<0||u>=1)return;
                var center=c-d*1.57f;
                float turn=angle+(e.index-1)*47;
                var r=Screen4(Rad4(turn));
                float v1=a*Fade4(u,.053f,.29f);
                Beam4(53,center-r*4,center+r*3.52f,1.56f,0x190e18,v1);
                Beam4(45,center-r*5.45f,center+r*4.48f,.74f,0xffbd49,v1,Air4+1);
                Film4(34,center,7.6f,7.6f,u,v1,Air4-3,turn+22);
            }
            if(e.phase=="rBlink"){
                float q=Ease4(t*1.89f);
                Beam4(57,o,c,5.85f,0xffab27,k,Floor4);
                for(int i=-1;i<=1;i+=2){
                    var end=Vector3.Lerp(o,c,q)+n*i*2.6f;
                    Beam4(43,o,end,2.36f,0xffc045,k,Veil4);
                    Beam4(52,o,end,.69f,0x220f13,k,Veil4+1);
                }
                for(int i=0;i<4;i++){
                    float u=(i+.5f)*.25f;
                    if(q<u)continue;
                    var mid=Vector3.Lerp(o,c,u);
                    Gilt4(mid,angle+27,2.29f,5.49f,k,Veil4+2);
                    Film4(30,mid,9.36f,9.36f,t,k*.9f,Veil4+4,angle);
                }
            }
            if(e.phase=="rDetonate"){
                float u=(t-e.index*.12f)*1.37f;if(u<0||u>=1)return;
                float v1=a*Fade4(u,.051f,.26f);
                float off=(e.index-1)*2.35f;
                var start=o+n*off;var end=c-n*off;
                Beam4(76,start,end,3.71f,0x19101a,v1,Air4-5);
                Beam4(43,start,end,2.81f,0xffad22,v1,Air4-3);
                Beam4(52,start,end,.94f,0xfff2c4,v1,Air4-1);
                var mid=Vector3.Lerp(o,c,(e.index+.77f)/3.6f);
                Film4(30,mid,13.7f,11.7f,u,v1,Veil4,angle-e.index*20);
                Scatter4(205,mid,1.6f,5.78f,6.62f,.76f,u,0xffc559,a,21,Air4,2.3f,.97f);
                Scatter4(54,mid,1.4f,5.2f,5.36f,.67f,u,0x22141c,a,10,Air4-2,2.1f,.65f);
            }
        }
    }
}
#endif
