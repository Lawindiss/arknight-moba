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
        // Each shield has a fixed orbit. Losing one stack does not teleport the others.
        float Orbit4(int j,float t)=>(j==0?3.46f:j==1?-.28f:4.71f)+Sin(t*1.78f+j)*.27f;
        Vector3 Plate4(Vector3 p,int i,float now)
        {
            float w=Orbit4(i,now);
            return p+right124*(3.16f*Cos(w))+up124*(1.93f+Sin(w)*2.44f+Sin(now*2.72f+i)*.19f)
                +camera.transform.forward*(2.3f*Sin(w));
        }
        void Armor4(Vector3 p,Unit unit,float now)
        {
            var guard=unit.mudrock1512;
            int layers=Clamp(guard.shields,0,3);
            bool hot=guard.rRemaining>0;
            bool raised=guard.qRemaining>0;
            float strength=unit.id==viewer?1:.86f;
            int heat=hot?0xff5830:0xffb554;
            if(raised||layers>0){
                var foot=p+up124*.17f;
                Film4(12,foot+up124*.35f,7.71f,5.1f,.43f,.78f,Veil4);
                Place4(66,foot,6.81f,6.81f,now*34,Hue4(heat,.46f*strength),Floor4,true);
                if(raised){
                    Place4(66,p+up124*2.45f,7.3f,7.24f,now*24,Hue4(0xffbd78,.26f*strength),Veil4);
                    Place4(148,p+up124*2.55f,7.34f,7.14f,0,Hue4(heat,(.36f+.1f*Sin(now*4))*strength),Veil4+2);
                }
            }
            for(int j=0;j<layers;j++){
                float w=Orbit4(j,now);
                float f=Sin(w),q=Cos(w);
                var at=Plate4(p,j,now);
                int z=f>.11f?Veil4+2:Air4-7;
                float a=strength*(f>.11f?.8f:1);
                float tilt=-q*.28f;
                float size=raised?1.1f:1;
                float width=(j==2?1.61f:1.74f)*size;
                var r=Screen4(tilt);
                var v=Perp4(r);
                Place4(2,at,3.69f,3.8f,0,Hue4(heat,a*.28f),z-1);
                // Slab, broken bevel, lit edge and a suspended glass core.
                Tile4(17,at-v*.35f,width*1.29f,1.84f*size,tilt,(j+1)%4,2,2,Hue4(0xffebcc,a),z);
                Tile4(17,at+v*.52f,width*1.18f,1.85f*size,tilt+.035f,j%2,2,2,Hue4(0xfff5e3,a),z+1);
                Place4(203,at,width*.99f,2.59f*size,tilt*Rad2Deg,Hue4(0xffdf93,a),z+2);
                Place4(205,at,width*.72f,1.83f*size,tilt*Rad2Deg,Hue4(0x352536,a),z+3);
                Place4(56,at,.85f,1.47f,tilt*Rad2Deg,Hue4(heat,(.87f+.12f*Sin(now*3))*a),z+4);
                if(rich4){
                    Place4(67,at,.65f,.9f,tilt*Rad2Deg,Hue4(0xfff1c1,.87f*a),z+5);
                    Tile4(17,at+v*(1.63f+.17f*Sin(now*3+j)),.5f,.42f,tilt+now*.69f,3,2,2,Hue4(0xffd7a6,a),z);
                }
            }
        }
        void Shatter4(Story4 s,Vector3 p,float t,float a)
        {
            var e=s.e;bool crack=e.action=="guardBreak";
            int j=Clamp(e.shields+(crack?0:-1),0,2);
            var at=Plate4(p,j,e.time);
            float w=Orbit4(j,e.time);
            float k=Fade4(t,.052f,.35f)*a;
            if(crack){
                Film4(15,at,7.6f,7.6f,t,k,Air4-2,w*Rad2Deg);
                Film4(17,at,6,6,t,k,Air4,w*Rad2Deg);
                Film4(14,at+up124*(1+t),6.4f,5.86f,t,k,Veil4);
                for(int b=0;b<9;b++){
                    float theta=w+(Noise4(b,19)-.5f)*5.2f;
                    float r=Noise4(b,4),v=e.time+theta;
                    var pos=at+Screen4(theta)*((1.39f+3.44f*r)*Ease4(t))+
                        up124*((3.5f+3*r)*t-7*t*t);
                    float size=(.5f+1.16f*r)*(1-t);
                    Tile4(17,pos,size,size*.92f,v+5*t, b%4,2,2,Hue4(0xffdfc1,k),Air4+1);
                }
                Scatter4(205,at,w,5.1f,4.7f,.39f,t,0xffc878,a,13,Air4+3,1.8f,.6f);
                if(t<.32f)Shine4(at,4.5f,0xff9144,k*(1-t/.32f));
            }else{
                Film4(14,p+up124*.82f,10,8,t,k,Veil4);
                Film4(16,at,5.53f,5.53f,t,.87f*k,Air4);
                Sweep4(20,p,2.3f+5*t,5.66f,2.58f+Ease4(t),1.48f,.13f,.35f,0xffce82,k,Floor4);
                Scatter4(205,p,PI*.5f,3,4.57f,.32f,t,0xffab49,a,14,Air4,1.2f,.7f);
                if(e.action=="cast"){
                    Sweep4(21,p,2*t,6.1f,3,3.1f,1.4f,0,0xffc164,.71f*k,Veil4);
                    Film4(15,p+up124*2,8.6f,8.6f,t,.7f*k,Veil4+2);
                }
            }
        }
    }
}
#endif
