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
        static readonly float[] Cuts4={-37,34,-11,68,-62,5,31,-22,81,-49};
        void PetalCut4(Vector3 c,float turn,float reach,float t,float k,bool fire)
        {
            var dir=Screen4(Rad4(turn));var up=Perp4(dir);
            var b=c+dir*(reach*(.46f+.6f*Ease4(t*2.95f)));
            var a=c-dir*(reach*(1.27f-.91f*Ease4(t)));
            Beam4(76,a,b,1.74f,0x3a050b,.88f*k,Air4-3,.13f);
            Beam4(43,a,b,1.37f,fire?0xffad49:0xff2121,k,Air4-1,.14f);
            Beam4(45,a+up*.09f,b+up*.09f,.44f,0xfff4d3,k,Air4+1,.11f);
            if(rich4)Place4(139,b-dir*.88f,3.74f,1.66f,turn,Hue4(0xff7134,.81f*k),Air4);
        }
        // Tapered, curved front inside the rectangular volume of the second skill.
        void ChiWave4(Vector3 start,Vector3 aim,Vector3 side,float length,float progress,float flip,float strength)
        {
            if(!room4||strength<.015f)return;
            for(int layer=0;layer<4;layer++){
                float depth=layer==0?4.61f:layer==1?3.75f:layer==2?2.34f:.67f;
                for(int i=0;i<=26;i++){
                    float v=i/26f,u=v*2-1,curve=Max(0,1-u*u);
                    float lead=length*(.13f+.87f*progress)-2.07f*(1-curve)-layer*.04f;
                    var edge=start+side*(u*flip*3.5f)+Vector3.up*(1.28f+.67f*u+.21f*curve);
                    var tip=edge+aim*Clamp(lead,0,length);
                    var root=edge+aim*Max(0,lead-depth*Sqrt(curve))-Vector3.up*(.3f*depth*curve);
                    NodeE(root,v,0,2,false);NodeE(tip,v,1,2,i>0);
                }
                Finish4(layer==0?76:layer==1?15:layer==2?186:45,
                    Hue4(layer==0?0x53081b:layer==1?0xfb2814:layer==2?0xff8a39:0xfff4c7,strength),Air4-5+layer);
            }
        }
        void Chixiao4(Story4 s,Vector3 p,float t,float a)
        {
            var e=s.e;int slot=e.audioSlot;
            Vector3 d=Forward4(s.a,s.b),v=Aim4(d),n=Perp4(v);
            float turn=Bearing3(d),yaw=Atan2(d.z,d.x),k=Fade4(t,.066f,.38f)*a;
            float sign=Vector3.Dot(v,right124)>0?1:-1;
            var c=s.b+up124*2.2f;var o=s.a+up124*1.76f;
            if(e.type=="attack"){
                float rot=yaw+sign*(Ease4(t*1.83f)-.5f)*1.96f;
                float r=Min(5.48f,(s.b-s.a).magnitude*.83f);
                Sweep4(76,s.a,rot,sign*2.84f,r,1.7f,1.12f,1.69f,0x5b0e17,k,Air4-4);
                Sweep4(43,s.a,rot,sign*3.18f,r,1.76f,1.11f,1.71f,0xff452d,k,Air4-2);
                Sweep4(133,s.a,rot+.18f,sign*2.76f,r+.18f,1.43f,1.22f,1.72f,0xffbb85,k,Air4-1);
                return;
            }
            if(e.type=="hit"){
                if(slot==2){
                    int id=s.seq;bool last=s.lastStrike;
                    float theta=turn+Cuts4[id]*sign;
                    float fade=Fade4(t,.052f,last?.52f:.26f)*a;
                    float span=last?10.84f:6.36f;
                    Film4(last?102:107+id,c,span,span,t,(last?1:.83f)*fade,Air4-1,turn);
                    // Keep the native hit on every target. Only the first receives the
                    // broad calligraphic cut. A multi-hit must not hide nearby heroes.
                    if(s.extra){
                        Place4(186,c,last?7.1f:5.3f,last?1.62f:1.13f,theta,Hue4(0xff542a,fade),Air4);
                        Place4(45,c,last?6.9f:4.89f,.5f,theta,Hue4(0xffefbf,fade),Air4+1);
                        if(last)Place4(137,c,3.71f,3.69f,theta,Hue4(0xffdb9f,fade),Air4+2);
                        return;
                    }
                    PetalCut4(c,theta,last?6.85f:4.06f,t,fade,id%2==0);
                    Scatter4(137,c,Rad4(theta),3.1f,last?5.6f:3.58f,.83f,t,0xffb985,fade,last?13:7,Air4+3,1.07f,1,e.id);
                    if(last){
                        PetalCut4(c,theta+92,5.83f,t,fade,true);
                        Film4(106,c+up124*1.67f,8.82f,9.7f,t,k,Veil4);
                        Shine4(c,4.71f,0xff7321,fade);
                    }
                    return;
                }
                int tex=slot<0?105:slot==0?97:99;
                float size=slot==1?9.27f:6.42f;
                Film4(tex,c,size,size,t,1.28f*k,Air4,turn);
                if(slot>=0 && !s.extra)PetalCut4(c,turn+(slot==0?37:-21)*sign,slot==0?3.21f:4.62f,t,k,slot==1);
                Scatter4(151,c,Rad4(turn),4.22f,slot==1?5.73f:3.71f,.4f,t,0xff6f46,a,slot==1?15:9,Air4+2,1.1f,1.47f,e.id);
                return;
            }
            if(e.type=="chen152"){
                float power=Ease4(t*3.61f);
                if(slot==0){
                    Vector3 dest=Vector3.Lerp(o,c,power*.8f);
                    float arc=.28f+1.29f*power,axis=yaw+sign*(.785f-.5f*arc);
                    Sweep4(76,s.a,axis,sign*arc,4.63f+power*2.85f,3.31f,1.04f,.79f,0x4c0b19,k,Veil4);
                    Sweep4(186,s.a,axis,sign*arc,4.94f+power*3.13f,2.02f,1.36f,.82f,0xff4326,k,Air4-5);
                    Beam4(76,o,dest,2.56f,0x5c0624,k,Air4-4,.32f);
                    Beam4(139,o,dest,1.44f,0xff5447,k,Air4-3,.26f);
                    Beam4(45,o,dest,1.12f,0xffdd96,k,Air4-1,.24f);
                    Place4(138,dest,2.37f,4.24f,turn+180,Hue4(0xff6b3c,k));
                }else if(slot==1){
                    Vector3 side=new Vector3(-d.z,0,d.x);
                    float len=e.range*(.22f+.78f*power);
                    var mid=s.a+d*(.5f*len);
                    Cell4(mid,d,side,len,6.89f);
                    Finish4(186,Hue4(0xc21423,.84f*k),Floor4);
                    Cell4(mid+Vector3.up*.49f,d,side,len,5.4f);
                    Finish4(15,Hue4(0xff582a,.68f*k),Veil4);
                    ChiWave4(s.a,d,side,e.range,power,sign,k);
                    Film4(100,mid+up124*1.38f,10.47f,6.97f,t,k,Veil4+1,turn);
                    Scatter4(137,mid+up124*.92f,Rad4(turn),2.91f,4.56f,.91f,t,0xffba64,a,13);
                }else{
                    // One stroke across the path per real slash, whether or not a victim is present.
                    int idx=Max(e.tick,0)%Cuts4.Length;bool final=e.final;
                    var side=new Vector3(-d.z,0,d.x);
                    float cross=Sin(Rad4(Cuts4[idx]));
                    float reach=e.range*Ease4(t*3.55f);
                    var u=s.a+d*.32f-side*(cross*3.41f)+Vector3.up*(1.44f-.65f*cross);
                    var b=s.a+side*(cross*3.41f)+d*reach+Vector3.up*(1.36f+.72f*cross);
                    Beam4(76,u,b,final?4.38f:2.17f,0x430815,k*.93f,Veil4,cross*.81f);
                    Beam4(186,u,b,final?3.67f:1.7f,idx%2==0?0xff3320:0xff7842,k,Air4-5,cross*.83f);
                    Beam4(45,u,b,final?1.25f:.51f,0xffedbc,k,Air4-4,cross*.84f);
                    if(final)Film4(102,Vector3.Lerp(u,b,.63f),13.75f,7.78f,t,k*.89f,Veil4+3,turn);
                }
                return;
            }
            if(e.type=="skill"){
                int clip=slot==0?96:slot==1?98:101;
                float u=slot==0?t*1.71f:slot==1?t*1.43f:t;
                Film4(clip,p+up124*1.74f,slot==1?11.7f:9.5f,9.43f,u,1.28f*Fade4(u,.053f,.44f)*a,Air4-5,turn);
                if(slot!=2)return;
                Film4(106,p+up124*2.71f,8.94f,9.38f,t,k,Veil4);
                for(int j=0;j<2;j++){
                    float z=PI*j+t*6.26f;
                    Sweep4(134,p,z,2.87f,3.38f-t,1.88f,1.28f,2.33f,0xff322b,k,Veil4);
                }
            }
        }
    }
}
#endif
