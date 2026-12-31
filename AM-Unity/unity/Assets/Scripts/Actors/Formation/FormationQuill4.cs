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
        void Arrow4(Vector3 p,Vector3 d,float length,float now)
        {
            float turn=Bearing3(d);
            var n=Perp4(d);
            float run=Max(1,Min(6.6f,length+.95f));
            Vector3 back=p-d*run;
            float flow=.36f*Sin(now*42);
            Beam4(47,back-d*.7f,p,3.15f,0x32144c,.92f,Air4-7,flow);
            Beam4(34,back,p,3.41f,0xbe69ff,.87f,Air4-5,flow);
            Beam4(43,back,p,1.65f,0xa031ea,.97f,Air4-3,flow*.65f);
            for(int i=-1;i<=1;i+=2){
                var tail=back+n*(.8f+flow)*i;
                Beam4(49,tail,p,1.10f,0xe182ff,.68f,Air4-2,.47f*i,.17f);
                Place4(38,p-d*1.56f+n*.48f*i,3.4f,1.63f,turn-14*i,Hue4(0xc26cff,.93f),Air4);
            }
            Place4(38,p-d*1.33f,4.63f,2.6f,turn,Hue4(0xffe1ff),Air4+1);
            Place4(39,p-d*.53f,3.39f,1.08f,turn,Hue4(0xf1bcff),Air4+2);
            Place4(37,p,2.31f,2.31f,turn+32,Hue4(0xfeabff,.9f),Air4+3);
        }
        void Quill4(Story4 s,Vector3 p,float t,float a)
        {
            var e=s.e;
            float k=Fade4(t,.107f,.44f)*a,turn=Bearing3(s.b-s.a);
            float side=Abs(turn)>90?-1:1;
            if(e.type=="skill"){
                var m=p+up124*1.75f;
                Film4(21,m,10.7f,9,t,1.26f*k,Veil4);
                Film4(22,m+up124*.9f,10,8,t,1.16f*k,Veil4+1);
                for(int i=0;i<2;i++){
                    float yaw=t*6.4f+PI*i;
                    float rad=3.76f-.81f*t;
                    var order=Sin(yaw)>.1f?Veil4:Air4-5;
                    Sweep4(34,p,yaw,3.22f,rad,2.78f,.76f,1.72f,0x8f44cf,k,order,1.4f);
                    Sweep4(134,p,yaw+.28f,2.39f,rad,1.22f,.88f,1.94f,0xf5b6ff,k,order+1,1.7f);
                }
                Scatter4(39,m,1.57f,3,4.77f,.47f,t,0xd881ff,k,13,Air4,1.4f);
            }else if(e.type=="attack"){
                var target=Visible(e.to);if(target==null||!target.alive)return;
                var c=Place124(target);float q=Ease4(t*1.51f),l=Fade4(t,.08f,.84f)*a;
                var muzzle=BowHand257(s.a,side,false);
                Film4(22,muzzle,8,8,t,k,Air4-4,turn);
                Film4(25,c+up124*2.33f,6.5f,6.5f,t,.68f*l,Veil4+2);
                Place4(40,c+up124*1.86f,7.18f-2.29f*q,7.18f-2.29f*q,45*(1-q),Hue4(0xee8cff,.91f*l),Air4-1);
                Place4(66,c,6,6,t*32,Hue4(0x732095,l),Floor4,true);
                Place4(40,c,6.3f,6.3f,-t*91,Hue4(0xf1a4ff,l),Floor4+1,true);
                if(t<.64f){
                    Beam4(43,muzzle-right124*2*side,muzzle+right124*2.3f*side,2.11f,0xe696ff,k);
                    Shine4(muzzle,3.42f,0xe388ff,k);
                }
                if(t>.63f){
                    var lead=c+up124*(2+8.65f*(1-t)/.37f);
                    Place4(38,lead,5.34f,2.26f,-89,Hue4(0xc978f7,l*.65f),Veil4);
                }
            }else{
                var c=s.b+up124*1.74f;
                Place4(78,c,7.6f,6.5f,turn+t*42,Hue4(0x382042,k),Air4-4);
                Film4(23,c,11.84f,11.84f,t,k*1.38f,Air4-1,turn);
                Film4(22,s.b+up124*.57f,11.05f,8.7f,t,k,Air4-3);
                float punch=Fade4(t,.033f,.21f)*a;
                var v=Screen4(Rad4(turn-66*side));
                Beam4(43,c-v*(8-6*t),c+v*2.64f,2.94f,0xae44fa,punch*.8f);
                Beam4(39,c-v*(7-6*t),c+v*2.56f,1.4f,0xffbfff,punch,Air4+1);
                Shine4(c,4.67f,0xed87ff,punch);
                Scatter4(39,c,Rad4(turn),5.36f,5.22f,.67f,t,0xf588ff,a,13,Air4+3,1.4f,2.4f);
                Sweep4(34,s.b,t*3.44f,5.5f,1.5f+2.3f*Ease4(t),2.7f,.2f,.8f,0xb358ff,k,Floor4);
            }
        }
    }
}
#endif
